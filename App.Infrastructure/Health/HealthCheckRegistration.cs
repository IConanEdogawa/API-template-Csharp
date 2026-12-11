using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace App.Infrastructure.Health
{
    public static class HealthCheckRegistration
    {
        public static IServiceCollection AddAppHealthChecks(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

            var checks = services.AddHealthChecks();
            checks.AddNpgSql(connectionString, name: "postgres");

#if (redis)
            var redisEnabled = !string.Equals(configuration["Redis:Enabled"], "false", StringComparison.OrdinalIgnoreCase);
            var redis = configuration.GetConnectionString("Redis");
            if (redisEnabled && !string.IsNullOrWhiteSpace(redis))
                checks.AddRedis(redis, name: "redis");
#endif
#if (rabbitmq)
            var rabbitHost = configuration["RabbitMq:Host"];
            var rabbitUser = configuration["RabbitMq:Username"];
            var rabbitPassword = configuration["RabbitMq:Password"];
            if (!string.IsNullOrWhiteSpace(rabbitHost)
                && !string.IsNullOrWhiteSpace(rabbitUser)
                && !string.IsNullOrWhiteSpace(rabbitPassword))
            {
                var port = configuration.GetValue("RabbitMq:Port", 5672);
                var virtualHost = configuration["RabbitMq:VirtualHost"];
                if (string.IsNullOrWhiteSpace(virtualHost))
                    virtualHost = "/";
                var uri = BuildAmqpUri(rabbitHost, port, virtualHost, rabbitUser, rabbitPassword);
                checks.AddCheck("rabbitmq", new RabbitMqHealthCheck(uri));
            }
#endif
            return services;
        }

#if (rabbitmq)
        private static Uri BuildAmqpUri(string host, int port, string virtualHost, string userName, string password)
        {
            var path = virtualHost == "/" ? "/" : "/" + virtualHost.TrimStart('/');
            return new UriBuilder("amqp", host, port, path)
            {
                UserName = userName,
                Password = password
            }.Uri;
        }
#endif
    }
}
