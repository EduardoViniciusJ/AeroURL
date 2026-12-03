using AeroUrl.Application.Features.UrlShortening;
using AeroUrl.Domain.Entities;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlShortening
{
    public class SyncIdCounterUseCaseTests
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeIdGenerator _idGenerator = new FakeIdGenerator();

        private readonly FakeShortUrlRepository _repository = new FakeShortUrlRepository();

        private readonly SyncIdCounterUseCase _useCase;

        public SyncIdCounterUseCaseTests()
        {
            _useCase = new SyncIdCounterUseCase(_repository, _idGenerator);
        }

        [Fact]
        public async Task Execute_CounterBehindDatabase_RaisesCounterToMaxId()
        {
            // The counter was lost (0), but the database already has ids up to 42.
            _repository.Seed(new ShortUrl(7, "code7", "https://example.com/7", Now));
            _repository.Seed(new ShortUrl(42, "code42", "https://example.com/42", Now));

            await _useCase.ExecuteAsync();

            Assert.Equal(42, _idGenerator.Current);
        }

        [Fact]
        public async Task Execute_EmptyDatabase_KeepsCounter()
        {
            await _useCase.ExecuteAsync();

            Assert.Equal(0, _idGenerator.Current);
        }

        [Fact]
        public async Task Execute_CounterAheadOfDatabase_DoesNotLowerCounter()
        {
            // Ids can be used without being saved (e.g. a failed save), so the counter may be ahead.
            await _idGenerator.EnsureMinimumAsync(100);
            _repository.Seed(new ShortUrl(42, "code42", "https://example.com/42", Now));

            await _useCase.ExecuteAsync();

            Assert.Equal(100, _idGenerator.Current);
        }
    }
}