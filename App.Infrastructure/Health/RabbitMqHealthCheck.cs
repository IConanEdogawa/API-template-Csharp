#if (rabbitmq)
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;

namespace App.Infrastructure.Health
{
    public sealed class RabbitMqHealthCheck : IHealthCheck
    {
        private readonly Uri _endpoint;

        public RabbitMqHealthCheck(Uri endpoint)
        {
            _endpoint = endpoint;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var factory = new ConnectionFactory { Uri = _endpoint };
                var connection = await factory.CreateConnectionAsync(cancellationToken);
                await connection.DisposeAsync();
                return HealthCheckResult.Healthy();
            }
            catch (Exception exception)
            {
                return HealthCheckResult.Unhealthy("RabbitMQ is not reachable.", exception);
            }
        }
    }
}
#endif
