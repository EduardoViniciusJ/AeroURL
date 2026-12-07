using AeroUrl.Api.Health;
using AeroUrl.UnitTests.Fakes;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AeroUrl.UnitTests.Health
{
    public class ReadinessProbeTests
    {
        private readonly FakeHealthCheckService _healthChecks = new FakeHealthCheckService();

        private readonly ManualTimeProvider _clock = new ManualTimeProvider(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));

        private readonly ReadinessProbe _probe;

        public ReadinessProbeTests()
        {
            _probe = new ReadinessProbe(_healthChecks, _clock);
        }

        [Fact]
        public async Task GetStatus_ManyCallsInsideTheWindow_RunTheChecksOnce()
        {
            for (int i = 0; i < 50; i++)
            {
                Assert.Equal(HealthStatus.Healthy, await _probe.GetStatusAsync());
            }

            Assert.Equal(1, _healthChecks.Calls);
        }

        [Fact]
        public async Task GetStatus_AfterTheWindow_RunsTheChecksAgainAndSeesTheChange()
        {
            await _probe.GetStatusAsync();
            _healthChecks.Status = HealthStatus.Unhealthy;

            _clock.Advance(ReadinessProbe.CacheFor - TimeSpan.FromSeconds(1));
            HealthStatus insideWindow = await _probe.GetStatusAsync();

            _clock.Advance(TimeSpan.FromSeconds(1));
            HealthStatus afterWindow = await _probe.GetStatusAsync();

            Assert.Equal(HealthStatus.Healthy, insideWindow);
            Assert.Equal(HealthStatus.Unhealthy, afterWindow);
            Assert.Equal(2, _healthChecks.Calls);
        }

        [Fact]
        public async Task GetStatus_ConcurrentCalls_RunTheChecksOnce()
        {
            Task<HealthStatus>[] calls = Enumerable.Range(0, 20).Select(i => _probe.GetStatusAsync()).ToArray();

            await Task.WhenAll(calls);

            Assert.Equal(1, _healthChecks.Calls);
        }
    }
}