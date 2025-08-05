using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SnackVoting.Extensions;
using SnackVoting.Models;
using SnackVoting.Services;
using System.Net;
using System.Text.Json;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace SnackVoting.Functions
{
    public class SnackHandler
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SnackHandler> _logger;
        private readonly DynamoDbService _dynamoService;
        private readonly AuthService _authService;

        public SnackHandler()
        {
            var services = new ServiceCollection();
            services.AddSnackVotingServices();
            _serviceProvider = services.BuildServiceProvider();
            
            _logger = _serviceProvider.GetRequiredService<ILogger<SnackHandler>>();
            _dynamoService = _serviceProvider.GetRequiredService<DynamoDbService>();
            _authService = _serviceProvider.GetRequiredService<AuthService>();
        }

        public async Task<APIGatewayProxyResponse> Handler(APIGatewayProxyRequest request, ILambdaContext context)
        {
            _logger.LogInformation("Processing request: {Method} {Path}", request.HttpMethod, request.Path);

            try
            {
                // Seed data on first run (idempotent)
                await _dynamoService.SeedDataAsync();

                return request.HttpMethod.ToUpper() switch
                {
                    "GET" when request.Path == "/api/snacks" => await GetSnacks(request),
                    "POST" when request.Path.StartsWith("/api/snacks/") && request.Path.EndsWith("/vote") => await VoteForSnack(request),
                    _ => CreateResponse(HttpStatusCode.NotFound, new { message = "Endpoint not found" })
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception in Lambda function");
                return CreateResponse(HttpStatusCode.InternalServerError, new { message = "Internal server error" });
            }
        }

        private async Task<APIGatewayProxyResponse> GetSnacks(APIGatewayProxyRequest request)
        {
            try
            {
                var snacks = await _dynamoService.GetAllSnacksAsync();
                return CreateResponse(HttpStatusCode.OK, snacks);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving snacks");
                return CreateResponse(HttpStatusCode.InternalServerError, new { message = "Error retrieving snacks" });
            }
        }

        private async Task<APIGatewayProxyResponse> VoteForSnack(APIGatewayProxyRequest request)
        {
            try
            {
                // Extract snack ID from path
                var pathParts = request.Path.Split('/');
                if (pathParts.Length < 4 || !int.TryParse(pathParts[3], out var snackId))
                {
                    return CreateResponse(HttpStatusCode.BadRequest, new { message = "Invalid snack ID" });
                }

                // Validate authentication
                var authHeader = request.Headers?.TryGetValue("Authorization", out var authValue) == true ? authValue :
                                request.Headers?.TryGetValue("authorization", out var authValueLower) == true ? authValueLower : null;
                
                if (string.IsNullOrEmpty(authHeader))
                {
                    return CreateResponse(HttpStatusCode.Unauthorized, new { message = "Authorization header required" });
                }

                var principal = await _authService.ValidateTokenAsync(authHeader);
                if (principal == null)
                {
                    return CreateResponse(HttpStatusCode.Unauthorized, new { message = "Invalid or expired token" });
                }

                var userId = _authService.GetUserIdFromToken(principal);
                if (string.IsNullOrEmpty(userId))
                {
                    return CreateResponse(HttpStatusCode.Unauthorized, new { message = "Unable to extract user ID from token" });
                }

                // Check if snack exists
                var existingSnack = await _dynamoService.GetSnackByIdAsync(snackId);
                if (existingSnack == null)
                {
                    return CreateResponse(HttpStatusCode.NotFound, new { message = "Snack not found" });
                }

                // Vote for snack
                var updatedSnack = await _dynamoService.VoteForSnackAsync(snackId, userId);
                
                _logger.LogInformation("Vote cast for snack {SnackName} (ID: {Id}) by user {UserId}. New vote count: {VoteCount}", 
                    updatedSnack.Name, snackId, userId, updatedSnack.VoteCount);

                return CreateResponse(HttpStatusCode.OK, updatedSnack);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already voted"))
            {
                return CreateResponse(HttpStatusCode.BadRequest, new { message = "You have already voted for this snack" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error voting for snack");
                return CreateResponse(HttpStatusCode.InternalServerError, new { message = "Error processing vote" });
            }
        }

        private static APIGatewayProxyResponse CreateResponse(HttpStatusCode statusCode, object body)
        {
            return new APIGatewayProxyResponse
            {
                StatusCode = (int)statusCode,
                Body = JsonSerializer.Serialize(body, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }),
                Headers = new Dictionary<string, string>
                {
                    { "Content-Type", "application/json" },
                    { "Access-Control-Allow-Origin", "*" },
                    { "Access-Control-Allow-Headers", "Content-Type,Authorization" },
                    { "Access-Control-Allow-Methods", "GET,POST,OPTIONS" }
                }
            };
        }
    }
}
