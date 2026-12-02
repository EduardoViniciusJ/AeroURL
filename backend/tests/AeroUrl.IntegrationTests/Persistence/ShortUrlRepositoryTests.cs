using AeroUrl.Core.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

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
        public async Task Add_DuplicateShortCode_ThrowsDbUpdateException()
        {
            await AddAsync(new ShortUrl(1, "k3G7Qa", "https://example.com/one", CreatedAt));

            DbUpdateException exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => AddAsync(new ShortUrl(2, "k3G7Qa", "https://example.com/two", CreatedAt)));

            PostgresException postgresError = Assert.IsType<PostgresException>(exception.InnerException);
            Assert.Equal(PostgresErrorCodes.UniqueViolation, postgresError.SqlState);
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
    }
}