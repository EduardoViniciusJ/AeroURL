using AeroUrl.Application.Abstractions.ShortCodes;

using StackExchange.Redis;

namespace AeroUrl.Infrastructure.Cache
{
    public class RedisIdGenerator : IIdGenerator
    {
        private const string CounterKey = "next_id";

        private static readonly string RaiseCounterScript = EmbeddedScripts.Load("raise-counter.lua");

        private readonly IConnectionMultiplexer _redis;

        public RedisIdGenerator(IConnectionMultiplexer redis)
        {
            _redis = redis;
        }

        public async Task<long> GetNextIdAsync()
        {
            IDatabase database = _redis.GetDatabase();

            return await database.StringIncrementAsync(CounterKey);
        }

        public async Task EnsureMinimumAsync(long minimum)
        {
            IDatabase database = _redis.GetDatabase();

            await database.ScriptEvaluateAsync(
                RaiseCounterScript,
                new RedisKey[] { CounterKey },
                new RedisValue[] { minimum });
        }
    }
}