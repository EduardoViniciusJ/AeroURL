using Microsoft.Extensions.Diagnostics.HealthChecks;

using StackExchange.Redis;

namespace AeroUrl.Api.Health
{
    // Ready check: Redis answers a PING on the connection the Api already uses.
    public class RedisHealthCheck : IHealthCheck
    {
        private readonly IConnectionMultiplexer _redis;

        public RedisHealthCheck(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            await _redis.GetDatabase().PingAsync();

            return HealthCheckResult.Healthy();
        }
    }
}