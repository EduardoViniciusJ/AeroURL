using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace AeroUrl.IntegrationTests.Persistence
{
    public class ShortUrlRepositoryTests : IClassFixture<PostgresFixture>, IAsyncLifetime
    {
        private static readonly DateTimeOffset CreatedAt =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly PostgresFixture _fixture;

        public ShortUrlRepositoryTests(PostgresFixture fixture)
        {
            _fixture = fixture;
        }

        public async Task InitializeAsync()
        {
            // Every test starts with an empty table.
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                await context.ShortUrls.ExecuteDeleteAsync();
            }
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        [Fact]
        public async Task GetByShortCode_ExistingCode_ReturnsShortUrl()
        {
            await AddAsync(new ShortUrl(1, "k3G7Qa", "https://example.com/page", CreatedAt));

            ShortUrl? found = await GetByShortCodeAsync("k3G7Qa");

            Assert.NotNull(found);
            Assert.Equal(1, found.Id);
            Assert.Equal("https://example.com/page", found.OriginalUrl);
        }

        [Fact]
        public async Task GetByShortCode_UnknownCode_ReturnsNull()
        {
            await AddAsync(new ShortUrl(1, "k3G7Qa", "https://example.com", CreatedAt));

            ShortUrl? found = await GetByShortCodeAsync("zzzzzz");

            Assert.Null(found);
        }

        [Fact]
        public async Task Add_DuplicateShortCode_ThrowsDuplicateShortCodeException()
        {
            await AddAsync(new ShortUrl(1, "k3G7Qa", "https://example.com/one", CreatedAt));

            DuplicateShortCodeException exception = await Assert.ThrowsAsync<DuplicateShortCodeException>(
                () => AddAsync(new ShortUrl(2, "k3G7Qa", "https://example.com/two", CreatedAt)));

            Assert.Equal("k3G7Qa", exception.ShortCode);
        }

        [Fact]
        public async Task Add_DuplicateId_ThrowsDuplicateShortCodeException()
        {
            await AddAsync(new ShortUrl(1, "k3G7Qa", "https://example.com/one", CreatedAt));

            await Assert.ThrowsAsync<DuplicateShortCodeException>(
                () => AddAsync(new ShortUrl(1, "x9Kp2W", "https://example.com/two", CreatedAt)));
        }

        [Fact]
        public async Task Add_AfterDuplicate_SameRepositorySavesNextLink()
        {
            await AddAsync(new ShortUrl(1, "first1", "https://example.com/1", CreatedAt));

            // Same context for both saves, as in one Api request (recovery B).
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrlRepository repository = new ShortUrlRepository(context);

                await Assert.ThrowsAsync<DuplicateShortCodeException>(
                    () => repository.AddAsync(new ShortUrl(1, "first1", "https://example.com/again", CreatedAt)));

                await repository.AddAsync(new ShortUrl(2, "second", "https://example.com/2", CreatedAt));
            }

            Assert.NotNull(await GetByShortCodeAsync("second"));
        }

        [Fact]
        public async Task GetByShortCodeAndOwner_OnlyTheOwnerFindsTheLink()
        {
            long ownerId = await AddUserAsync("Ana");
            long otherUserId = await AddUserAsync("Bruno");
            await AddAsync(new ShortUrl(1, "owned1", "https://example.com/owned", CreatedAt, ownerId));
            await AddAsync(new ShortUrl(2, "anon01", "https://example.com/anonymous", CreatedAt));

            Assert.NotNull(await GetByShortCodeAndOwnerAsync("owned1", ownerId));
            Assert.Null(await GetByShortCodeAndOwnerAsync("owned1", otherUserId));
            Assert.Null(await GetByShortCodeAndOwnerAsync("anon01", ownerId));
            Assert.Null(await GetByShortCodeAndOwnerAsync("zzzzzz", ownerId));
        }

        [Fact]
        public async Task GetMaxId_EmptyTable_ReturnsZero()
        {
            long maxId = await GetMaxIdAsync();

            Assert.Equal(0, maxId);
        }

        [Fact]
        public async Task GetMaxId_WithLinks_ReturnsHighestId()
        {
            await AddAsync(new ShortUrl(7, "code07", "https://example.com/7", CreatedAt));
            await AddAsync(new ShortUrl(42, "code42", "https://example.com/42", CreatedAt));
            await AddAsync(new ShortUrl(15, "code15", "https://example.com/15", CreatedAt));

            long maxId = await GetMaxIdAsync();

            Assert.Equal(42, maxId);
        }

        // Each call uses its own context and repository, like separate requests in the API.
        private async Task AddAsync(ShortUrl shortUrl)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrlRepository repository = new ShortUrlRepository(context);
                await repository.AddAsync(shortUrl);
            }
        }

        private async Task<ShortUrl?> GetByShortCodeAsync(string shortCode)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrlRepository repository = new ShortUrlRepository(context);
                return await repository.GetByShortCodeAsync(shortCode);
            }
        }

        private async Task<ShortUrl?> GetByShortCodeAndOwnerAsync(string shortCode, long ownerId)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrlRepository repository = new ShortUrlRepository(context);
                return await repository.GetByShortCodeAndOwnerAsync(shortCode, ownerId);
            }
        }

        private async Task<long> AddUserAsync(string displayName)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                User user = new User(displayName, CreatedAt);
                context.Users.Add(user);
                await context.SaveChangesAsync();

                return user.Id;
            }
        }

        private async Task<long> GetMaxIdAsync()
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrlRepository repository = new ShortUrlRepository(context);
                return await repository.GetMaxIdAsync();
            }
        }
    }
}