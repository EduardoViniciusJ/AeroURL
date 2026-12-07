using AeroUrl.Infrastructure.Cache;

using StackExchange.Redis;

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
        public async Task GetNextId_ConcurrentCallsFromTwoConnections_ReturnsEveryIdExactlyOnce()
        {
            const int WorkersPerConnection = 25;
            const int CallsPerWorker = 200;

            // Two connections, as two Api instances behind the load balancer.
            await using (ConnectionMultiplexer secondConnection = await ConnectionMultiplexer.ConnectAsync(_fixture.ConnectionString))
            {
                RedisIdGenerator[] instances = new RedisIdGenerator[] { _generator, new RedisIdGenerator(secondConnection) };

                // At most 50 calls in flight: real concurrency on the server, without a queue of 10,000
                // waiting on one connection, which used to time out on a busy machine (not a wrong id).
                IEnumerable<Task<List<long>>> workers = instances
                    .SelectMany(instance => Enumerable.Range(0, WorkersPerConnection).Select(_ => TakeIdsAsync(instance, CallsPerWorker)));

                List<long>[] results = await Task.WhenAll(workers);
                long[] ids = results.SelectMany(list => list).OrderBy(id => id).ToArray();

                // 10,000 ids, no repeat and no gap: exactly 1..10,000.
                Assert.Equal(Enumerable.Range(1, 10_000).Select(id => (long)id), ids);
            }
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

        private static async Task<List<long>> TakeIdsAsync(RedisIdGenerator generator, int count)
        {
            List<long> ids = new List<long>(count);

            for (int i = 0; i < count; i++)
            {
                ids.Add(await generator.GetNextIdAsync());
            }

            return ids;
        }
    }
}