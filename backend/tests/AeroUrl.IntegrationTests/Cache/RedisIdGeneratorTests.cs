using AeroUrl.Infrastructure.Cache;

namespace AeroUrl.IntegrationTests.Cache
{
    public class RedisIdGeneratorTests : IClassFixture<RedisFixture>, IAsyncLifetime
    {
        private readonly RedisFixture _fixture;

        private readonly RedisIdGenerator _generator;

        public RedisIdGeneratorTests(RedisFixture fixture)
        {
            _fixture = fixture;
            _generator = new RedisIdGenerator(fixture.Connection);
        }

        public async Task InitializeAsync()
        {
            // Every test starts with an empty counter.
            await _fixture.Connection.GetDatabase().KeyDeleteAsync("next_id");
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        [Fact]
        public async Task GetNextId_EmptyCounter_ReturnsOne()
        {
            long id = await _generator.GetNextIdAsync();

            Assert.Equal(1, id);
        }

        [Fact]
        public async Task GetNextId_ConcurrentCalls_ReturnsUniqueIds()
        {
            IEnumerable<Task<long>> calls = Enumerable.Range(0, 10_000)
                .Select(_ => _generator.GetNextIdAsync());

            long[] ids = await Task.WhenAll(calls);

            Assert.Equal(10_000, ids.Distinct().Count());
        }

        [Fact]
        public async Task EnsureMinimum_CounterBehind_RaisesCounter()
        {
            await _generator.EnsureMinimumAsync(100);

            long id = await _generator.GetNextIdAsync();

            Assert.Equal(101, id);
        }

        [Fact]
        public async Task EnsureMinimum_CounterAhead_KeepsCounter()
        {
            await _generator.EnsureMinimumAsync(105);
            await _generator.EnsureMinimumAsync(100);

            long id = await _generator.GetNextIdAsync();

            Assert.Equal(106, id);
        }

        [Fact]
        public async Task EnsureMinimum_ConcurrentCalls_EndsAtHighestValue()
        {
            IEnumerable<Task> calls = Enumerable.Range(1, 500)
                .Select(value => _generator.EnsureMinimumAsync(value));

            await Task.WhenAll(calls);

            long id = await _generator.GetNextIdAsync();

            Assert.Equal(501, id);
        }
    }
}
