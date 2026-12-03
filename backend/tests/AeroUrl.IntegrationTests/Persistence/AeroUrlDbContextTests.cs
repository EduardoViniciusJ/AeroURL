using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace AeroUrl.IntegrationTests.Persistence
{
    public class AeroUrlDbContextTests : IClassFixture<PostgresFixture>, IAsyncLifetime
    {
        private static readonly DateTimeOffset CreatedAt =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly PostgresFixture _fixture;

        public AeroUrlDbContextTests(PostgresFixture fixture)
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
        public async Task Migrate_EmptyDatabase_AppliesAllMigrations()
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                IEnumerable<string> applied = await context.Database.GetAppliedMigrationsAsync();
                IEnumerable<string> pending = await context.Database.GetPendingMigrationsAsync();

                Assert.Contains(applied, migration => migration.EndsWith("_InitialCreate"));
                Assert.Empty(pending);
            }
        }

        [Fact]
        public async Task SaveAndRead_ValidShortUrl_ReturnsSameData()
        {
            await SaveAsync(new ShortUrl(1, "k3G7Qa", "https://example.com/page?q=1", CreatedAt));

            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrl? saved = await context.ShortUrls.SingleOrDefaultAsync(shortUrl => shortUrl.ShortCode == "k3G7Qa");

                Assert.NotNull(saved);
                Assert.Equal(1, saved.Id);
                Assert.Equal("https://example.com/page?q=1", saved.OriginalUrl);
                Assert.Equal(CreatedAt, saved.CreatedAt);
            }
        }

        [Fact]
        public async Task Read_NewShortUrl_HasNoClicks()
        {
            await SaveAsync(new ShortUrl(1, "k3G7Qa", "https://example.com", CreatedAt));

            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ShortUrl saved = await context.ShortUrls.SingleAsync(shortUrl => shortUrl.Id == 1);

                Assert.Equal(0, saved.ClickCount);
                Assert.Null(saved.LastClickedAt);
            }
        }

        [Fact]
        public async Task Save_DuplicateShortCode_ThrowsUniqueViolation()
        {
            await SaveAsync(new ShortUrl(1, "k3G7Qa", "https://example.com/one", CreatedAt));

            DbUpdateException exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => SaveAsync(new ShortUrl(2, "k3G7Qa", "https://example.com/two", CreatedAt)));

            PostgresException postgresError = Assert.IsType<PostgresException>(exception.InnerException);
            Assert.Equal(PostgresErrorCodes.UniqueViolation, postgresError.SqlState);
            Assert.Equal("ix_short_urls_short_code", postgresError.ConstraintName);
        }

        // Saves with its own context, so reads in the test never come from EF's memory.
        private async Task SaveAsync(ShortUrl shortUrl)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                context.ShortUrls.Add(shortUrl);
                await context.SaveChangesAsync();
            }
        }
    }
}