using AeroUrl.Application.Abstractions.ShortCodes;

namespace AeroUrl.UnitTests.Fakes
{
    // In-memory counter that behaves like INCR and the "raise, never lower" script.
    public class FakeIdGenerator : IIdGenerator
    {
        private long _counter;

        public int Calls { get; private set; }

        // Current value of the counter, like GET next_id.
        public long Current
        {
            get { return _counter; }
        }

        public Task<long> GetNextIdAsync()
        {
            Calls++;
            _counter++;

            return Task.FromResult(_counter);
        }

        public Task EnsureMinimumAsync(long minimum)
        {
            if (minimum > _counter)
            {
                _counter = minimum;
            }

            return Task.CompletedTask;
        }
    }
}