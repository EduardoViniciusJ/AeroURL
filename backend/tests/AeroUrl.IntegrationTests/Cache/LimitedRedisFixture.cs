using StackExchange.Redis;

using Testcontainers.Redis;

namespace AeroUrl.IntegrationTests.Cache
{
    // Redis with a tiny memory limit and the same eviction policy as docker-compose.yml.
    public class LimitedRedisFixture : IAsyncLifetime
    {
        private readonly RedisContainer _container = new RedisBuilder("redis:8")
            .WithCommand("--maxmemory", "4mb", "--maxmemory-policy", "volatile-lru")
            .Build();

        public IConnectionMultiplexer Connection { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            await _container.StartAsync();

            Connection = await ConnectionMultiplexer.ConnectAsync(_container.GetConnectionString());
        }

        public async Task DisposeAsync()
        {
            await Connection.DisposeAsync();
            await _container.DisposeAsync();
        }
    }
}