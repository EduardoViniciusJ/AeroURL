using AeroUrl.Infrastructure.Messaging;

using Microsoft.Extensions.Diagnostics.HealthChecks;

using RabbitMQ.Client;

namespace AeroUrl.Api.Health
{
    // Ready check: a connection to RabbitMQ opens. ReadinessProbe caches the answer, so a caller
    // cannot make the Api open one connection per request.
    public class RabbitMqHealthCheck : IHealthCheck
    {
        private readonly ConnectionFactory _factory;

        public RabbitMqHealthCheck(RabbitMqOptions options)
        {
            _factory = new ConnectionFactory
            {
                Uri = options.ConnectionUri,
                ClientProvidedName = options.ClientName + "-health",
                RequestedConnectionTimeout = HealthSetup.CheckTimeout
            };
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            await using (IConnection connection = await _factory.CreateConnectionAsync(cancellationToken))
            {
                await connection.CloseAsync(cancellationToken);
            }

            return HealthCheckResult.Healthy();
        }
    }
}