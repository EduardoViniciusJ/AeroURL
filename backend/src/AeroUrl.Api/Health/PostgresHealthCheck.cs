using AeroUrl.Infrastructure.Persistence;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AeroUrl.Api.Health
{
    // Ready check: the database answers. Only for /health/ready, never for the load balancer (T28).
    public class PostgresHealthCheck : IHealthCheck
    {
        private readonly AeroUrlDbContext _context;

        public PostgresHealthCheck(AeroUrlDbContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            bool canConnect = await _context.Database.CanConnectAsync(cancellationToken);

            return canConnect ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
    }
}