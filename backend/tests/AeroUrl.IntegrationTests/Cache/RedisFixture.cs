using StackExchange.Redis;

using Testcontainers.Redis;

namespace AeroUrl.IntegrationTests.Cache
{
    public class RedisFixture : IAsyncLifetime
    {
        private readonly RedisContainer _container = new RedisBuilder("redis:8").Build();

        public IConnectionMultiplexer Connection { get; private set; } = null!;

        public string ConnectionString
        {
            get { return _container.GetConnectionString(); }
        }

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