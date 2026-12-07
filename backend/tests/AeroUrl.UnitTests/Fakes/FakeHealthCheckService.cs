using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AeroUrl.UnitTests.Fakes
{
    // Returns the status the test chooses and counts how many times the checks ran.
    public class FakeHealthCheckService : HealthCheckService
    {
        public HealthStatus Status { get; set; } = HealthStatus.Healthy;

        public int Calls { get; private set; }

        public override Task<HealthReport> CheckHealthAsync(
            Func<HealthCheckRegistration, bool>? predicate,
            CancellationToken cancellationToken = default)
        {
            Calls++;

            Dictionary<string, HealthReportEntry> entries = new Dictionary<string, HealthReportEntry>
            {
                ["fake"] = new HealthReportEntry(Status, null, TimeSpan.Zero, null, null)
            };

            return Task.FromResult(new HealthReport(entries, TimeSpan.Zero));
        }
    }
}