using Amazon.DynamoDBv2;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SnackVoting.Services;

namespace SnackVoting.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddSnackVotingServices(this IServiceCollection services)
        {
            // Add AWS services
            services.AddSingleton<IAmazonDynamoDB, AmazonDynamoDBClient>();
            
            // Add HTTP client for auth service
            services.AddHttpClient<AuthService>();
            
            // Add application services
            services.AddSingleton<DynamoDbService>();
            services.AddSingleton<AuthService>();
            
            // Add logging
            services.AddLogging(builder =>
            {
                builder.AddConsole();
                builder.SetMinimumLevel(LogLevel.Information);
            });

            return services;
        }
    }
}
