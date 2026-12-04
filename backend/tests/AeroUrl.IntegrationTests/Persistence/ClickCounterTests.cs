using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace AeroUrl.IntegrationTests.Persistence
{
    public class ClickCounterTests : IClassFixture<PostgresFixture>, IAsyncLifetime
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly PostgresFixture _fixture;

        public ClickCounterTests(PostgresFixture fixture)
        {
            _fixture = fixture;
        }

        public async Task InitializeAsync()
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                await context.ShortUrls.ExecuteDeleteAsync();
                await context.Set<ProcessedClickEvent>().ExecuteDeleteAsync();

                context.ShortUrls.Add(new ShortUrl(1, "abc123", "https://example.com/a", Now));
                context.ShortUrls.Add(new ShortUrl(2, "xyz789", "https://example.com/b", Now));
                await context.SaveChangesAsync();
            }
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        [Fact]
        public async Task Record_NEvents_AddsNClicksToEachLink()
        {
            List<ClickEvent> events = new List<ClickEvent>();
            events.AddRange(Enumerable.Range(0, 7).Select(_ => NewEvent("abc123", Now)));
            events.AddRange(Enumerable.Range(0, 3).Select(_ => NewEvent("xyz789", Now)));

            int counted = await RecordAsync(events);

            Assert.Equal(10, counted);
            Assert.Equal(7, (await GetAsync("abc123")).ClickCount);
            Assert.Equal(3, (await GetAsync("xyz789")).ClickCount);
        }

        [Fact]
        public async Task Record_SameEventsAgain_CountsThemOnlyOnce()
        {
            List<ClickEvent> events = Enumerable.Range(0, 5).Select(_ => NewEvent("abc123", Now)).ToList();

            await RecordAsync(events);
            int countedAgain = await RecordAsync(events);

            Assert.Equal(0, countedAgain);
            Assert.Equal(5, (await GetAsync("abc123")).ClickCount);
        }

        [Fact]
        public async Task Record_KeepsTheMostRecentClickDate()
        {
            await RecordAsync(new[] { NewEvent("abc123", Now.AddMinutes(1)), NewEvent("abc123", Now.AddMinutes(3)) });

            // An older event arriving late must not move the date back.
            await RecordAsync(new[] { NewEvent("abc123", Now) });

            ShortUrl link = await GetAsync("abc123");
            Assert.Equal(Now.AddMinutes(3), link.LastClickedAt);
            Assert.Equal(3, link.ClickCount);
        }

        [Fact]
        public async Task Record_LinkThatDoesNotExist_IsIgnoredWithoutError()
        {
            int counted = await RecordAsync(new[] { NewEvent("gone00", Now) });

            Assert.Equal(1, counted);
            Assert.Equal(0, (await GetAsync("abc123")).ClickCount);
        }

        [Fact]
        public async Task DeleteProcessedBefore_RemovesOnlyOldEvents()
        {
            await RecordAsync(new[] { NewEvent("abc123", Now) }, processedAt: Now.AddDays(-8));
            await RecordAsync(new[] { NewEvent("abc123", Now) }, processedAt: Now.AddDays(-1));

            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ClickCounter counter = new ClickCounter(context, new FixedClock(Now));

                int deleted = await counter.DeleteProcessedBeforeAsync(Now.AddDays(-7), CancellationToken.None);

                Assert.Equal(1, deleted);
                Assert.Equal(1, await context.Set<ProcessedClickEvent>().CountAsync());
            }
        }

        private async Task<int> RecordAsync(IReadOnlyCollection<ClickEvent> events, DateTimeOffset? processedAt = null)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                ClickCounter counter = new ClickCounter(context, new FixedClock(processedAt ?? Now));

                return await counter.RecordAsync(events, CancellationToken.None);
            }
        }

        private async Task<ShortUrl> GetAsync(string shortCode)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                return await context.ShortUrls.AsNoTracking().SingleAsync(shortUrl => shortUrl.ShortCode == shortCode);
            }
        }

        private static ClickEvent NewEvent(string shortCode, DateTimeOffset occurredAt)
        {
            return new ClickEvent(Guid.CreateVersion7(occurredAt), shortCode, occurredAt);
        }

        private class FixedClock : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedClock(DateTimeOffset now)
            {
                _now = now;
            }

            public override DateTimeOffset GetUtcNow()
            {
                return _now;
            }
        }
    }
}