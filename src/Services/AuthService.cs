using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace SnackVoting.Services
{
    public class AuthService
    {
        private readonly ILogger<AuthService> _logger;
        private readonly string _userPoolId;
        private readonly string _region;
        private readonly HttpClient _httpClient;

        public AuthService(ILogger<AuthService> logger, HttpClient httpClient)
        {
            _logger = logger;
            _httpClient = httpClient;
            _userPoolId = Environment.GetEnvironmentVariable("USER_POOL_ID") ?? "";
            _region = Environment.GetEnvironmentVariable("AWS_REGION") ?? "us-east-1";
        }

        public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                    return null;

                // Remove "Bearer " prefix if present
                if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    token = token.Substring(7);
                }

                var handler = new JwtSecurityTokenHandler();
                
                // Parse token without validation first to get kid
                var jsonToken = handler.ReadJwtToken(token);
                var kid = jsonToken.Header.Kid;

                // Get JWKS from Cognito
                var jwks = await GetJwksAsync();
                var key = FindKey(jwks, kid);
                
                if (key == null)
                {
                    _logger.LogWarning("Unable to find key {Kid} in JWKS", kid);
                    return null;
                }

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateIssuer = true,
                    ValidIssuer = $"https://cognito-idp.{_region}.amazonaws.com/{_userPoolId}",
                    ValidateAudience = true,
                    ValidAudience = Environment.GetEnvironmentVariable("USER_POOL_CLIENT_ID"),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5)
                };

                var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);
                return principal;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating JWT token");
                return null;
            }
        }

        public string? GetUserIdFromToken(ClaimsPrincipal principal)
        {
            return principal?.FindFirst("sub")?.Value ?? principal?.FindFirst("cognito:username")?.Value;
        }

        private async Task<JsonDocument> GetJwksAsync()
        {
            var jwksUri = $"https://cognito-idp.{_region}.amazonaws.com/{_userPoolId}/.well-known/jwks.json";
            var response = await _httpClient.GetStringAsync(jwksUri);
            return JsonDocument.Parse(response);
        }

        private SecurityKey? FindKey(JsonDocument jwks, string kid)
        {
            try
            {
                var keys = jwks.RootElement.GetProperty("keys");
                
                foreach (var key in keys.EnumerateArray())
                {
                    if (key.GetProperty("kid").GetString() == kid)
                    {
                        var n = key.GetProperty("n").GetString();
                        var e = key.GetProperty("e").GetString();
                        
                        if (n != null && e != null)
                        {
                            var rsa = System.Security.Cryptography.RSA.Create();
                            rsa.ImportParameters(new System.Security.Cryptography.RSAParameters
                            {
                                Modulus = Base64UrlEncoder.DecodeBytes(n),
                                Exponent = Base64UrlEncoder.DecodeBytes(e)
                            });
                            return new RsaSecurityKey(rsa);
                        }
                    }
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error finding key in JWKS");
                return null;
            }
        }
    }
}
