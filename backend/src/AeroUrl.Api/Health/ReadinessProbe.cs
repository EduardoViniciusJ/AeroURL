using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AeroUrl.Api.Health
{
    // Runs the ready checks at most once every CacheFor. /health/ready is public (it passes through Traefik),
    // so without this anyone could make the Api hit Postgres, Redis and RabbitMQ on every request.
    public class ReadinessProbe
    {
        public static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(10);

        private readonly HealthCheckService _healthChecks;

        private readonly TimeProvider _timeProvider;

        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

        private HealthStatus _lastStatus = HealthStatus.Unhealthy;

        private DateTimeOffset? _checkedAt;

        public ReadinessProbe(HealthCheckService healthChecks, TimeProvider timeProvider)
        {
            _healthChecks = healthChecks;
            _timeProvider = timeProvider;
        }

        public async Task<HealthStatus> GetStatusAsync()
        {
            // One caller runs the checks; the others wait and reuse the answer.
            await _lock.WaitAsync();

            try
            {
                DateTimeOffset now = _timeProvider.GetUtcNow();

                if (_checkedAt is not null && now - _checkedAt.Value < CacheFor)
                {
                    return _lastStatus;
                }

                // Not the request's token: a caller that gives up must not cancel the answer shared with others.
                HealthReport report = await _healthChecks.CheckHealthAsync(CancellationToken.None);

                _lastStatus = report.Status;
                _checkedAt = now;

                return _lastStatus;
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}