using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;

namespace AeroUrl.UnitTests.Fakes
{
    // In-memory table with the same rule as the database: id and code are unique.
    public class FakeShortUrlRepository : IShortUrlRepository
    {
        private readonly List<ShortUrl> _links = new List<ShortUrl>();

        public int AddCalls { get; private set; }

        public int GetCalls { get; private set; }

        // When true, every save fails as a duplicate, like a counter stuck behind.
        public bool AlwaysDuplicate { get; set; }

        public IReadOnlyList<ShortUrl> Links
        {
            get { return _links; }
        }

        // Puts a link straight into the "table", without counting as a save.
        public void Seed(ShortUrl shortUrl)
        {
            _links.Add(shortUrl);
        }

        public Task AddAsync(ShortUrl shortUrl)
        {
            AddCalls++;

            bool exists = _links.Any(link => link.Id == shortUrl.Id || link.ShortCode == shortUrl.ShortCode);

            if (AlwaysDuplicate || exists)
            {
                throw new DuplicateShortCodeException(shortUrl.ShortCode, new InvalidOperationException("Fake unique violation."));
            }

            _links.Add(shortUrl);

            return Task.CompletedTask;
        }

        public Task<ShortUrl?> GetByShortCodeAsync(string shortCode)
        {
            GetCalls++;

            return Task.FromResult(_links.SingleOrDefault(link => link.ShortCode == shortCode));
        }

        public Task<ShortUrl?> GetByShortCodeAndOwnerAsync(string shortCode, long ownerId)
        {
            GetCalls++;

            return Task.FromResult(_links.SingleOrDefault(link => link.ShortCode == shortCode && link.OwnerId == ownerId));
        }

        public int DeleteCalls { get; private set; }

        public Task<IReadOnlyList<ShortUrl>> ListByOwnerAsync(long ownerId, long? beforeId, int count)
        {
            IReadOnlyList<ShortUrl> page = _links
                .Where(link => link.OwnerId == ownerId && (beforeId is null || link.Id < beforeId))
                .OrderByDescending(link => link.Id)
                .Take(count)
                .ToList();

            return Task.FromResult(page);
        }

        public Task<bool> DeleteByShortCodeAndOwnerAsync(string shortCode, long ownerId)
        {
            DeleteCalls++;

            int removed = _links.RemoveAll(link => link.ShortCode == shortCode && link.OwnerId == ownerId);

            return Task.FromResult(removed > 0);
        }

        public Task<long> GetMaxIdAsync()
        {
            long maxId = _links.Count == 0 ? 0 : _links.Max(link => link.Id);

            return Task.FromResult(maxId);
        }
    }
}