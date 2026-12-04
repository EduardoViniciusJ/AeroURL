using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Features.UrlAnalytics;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlAnalytics
{
    public class RecordClicksUseCaseTests
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeClickCounter _counter = new FakeClickCounter();

        private readonly RecordClicksUseCase _useCase;

        public RecordClicksUseCaseTests()
        {
            _useCase = new RecordClicksUseCase(_counter);
        }

        [Fact]
        public async Task Execute_ValidEvents_SendsAllInOneCall()
        {
            int counted = await _useCase.ExecuteAsync(new[] { NewEvent("abc123"), NewEvent("abc123"), NewEvent("xyz789") }, CancellationToken.None);

            Assert.Equal(3, counted);
            Assert.Equal(3, Assert.Single(_counter.RecordedBatches).Count);
        }

        [Fact]
        public async Task Execute_SameEventTwiceInBatch_SendsItOnce()
        {
            ClickEvent clickEvent = NewEvent("abc123");

            await _useCase.ExecuteAsync(new[] { clickEvent, clickEvent }, CancellationToken.None);

            Assert.Single(Assert.Single(_counter.RecordedBatches));
        }

        [Fact]
        public async Task Execute_ShortCodeTooLong_IsIgnored()
        {
            int counted = await _useCase.ExecuteAsync(new[] { NewEvent(new string('a', 17)) }, CancellationToken.None);

            Assert.Equal(0, counted);
            Assert.Empty(_counter.RecordedBatches);
        }

        [Fact]
        public async Task Execute_EmptyBatch_DoesNotCallDatabase()
        {
            int counted = await _useCase.ExecuteAsync(Array.Empty<ClickEvent>(), CancellationToken.None);

            Assert.Equal(0, counted);
            Assert.Empty(_counter.RecordedBatches);
        }

        [Fact]
        public async Task Purge_DeletesEventsOlderThanSevenDays()
        {
            PurgeProcessedClicksUseCase purge = new PurgeProcessedClicksUseCase(_counter, new FixedTimeProvider(Now));

            await purge.ExecuteAsync(CancellationToken.None);

            Assert.Equal(Now.AddDays(-7), _counter.LastCutoff);
        }

        private static ClickEvent NewEvent(string shortCode)
        {
            return new ClickEvent(Guid.NewGuid(), shortCode, Now);
        }
    }
}