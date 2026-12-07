namespace AeroUrl.UnitTests.Fakes
{
    // A clock the test moves forward by hand, to check time windows without waiting.
    public class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public ManualTimeProvider(DateTimeOffset start)
        {
            _now = start;
        }

        public void Advance(TimeSpan duration)
        {
            _now = _now.Add(duration);
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }
    }
}