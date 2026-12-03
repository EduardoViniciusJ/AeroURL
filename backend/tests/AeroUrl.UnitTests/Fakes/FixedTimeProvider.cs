namespace AeroUrl.UnitTests.Fakes
{
    // Always returns the same "now", so CreatedAt is predictable in tests.
    public class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}