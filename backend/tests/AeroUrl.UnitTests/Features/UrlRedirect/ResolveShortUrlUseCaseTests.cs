using AeroUrl.Application.Abstractions.Messaging;
using AeroUrl.Application.Features.UrlRedirect;
using AeroUrl.Domain.Entities;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlRedirect
{
    public class ResolveShortUrlUseCaseTests
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeUrlCache _cache = new FakeUrlCache();

        private readonly FakeShortUrlRepository _repository = new FakeShortUrlRepository();

        private readonly FakeClickEventQueue _clicks = new FakeClickEventQueue();

        private readonly ResolveShortUrlUseCase _useCase;

        public ResolveShortUrlUseCaseTests()
        {
            // FakeShortCodeEncoder only accepts codes like "code42".
            _useCase = new ResolveShortUrlUseCase(
                new FakeShortCodeEncoder(),
                _cache,
                _repository,
                _clicks,
                new FixedTimeProvider(Now));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-code")]
        [InlineData("code12345678901234")]
        public async Task Execute_MalformedCode_ReturnsNullWithoutCacheOrDatabase(string shortCode)
        {
            string? url = await _useCase.ExecuteAsync(shortCode);

            Assert.Null(url);
            Assert.Equal(0, _cache.GetCalls);
            Assert.Equal(0, _repository.GetCalls);
        }

        [Fact]
        public async Task Execute_CacheFound_ReturnsUrlWithoutDatabase()
        {
            await _cache.SetAsync("code1", "https://example.com/cached");

            string? url = await _useCase.ExecuteAsync("code1");

            Assert.Equal("https://example.com/cached", url);
            Assert.Equal(0, _repository.GetCalls);
        }

        [Fact]
        public async Task Execute_CacheNotFound_ReturnsNullWithoutDatabase()
        {
            await _cache.SetNotFoundAsync("code1");

            string? url = await _useCase.ExecuteAsync("code1");

            Assert.Null(url);
            Assert.Equal(0, _repository.GetCalls);
        }

        [Fact]
        public async Task Execute_CacheMissAndLinkInDatabase_ReturnsUrlAndCachesIt()
        {
            _repository.Seed(new ShortUrl(1, "code1", "https://example.com/db", Now));

            string? url = await _useCase.ExecuteAsync("code1");

            Assert.Equal("https://example.com/db", url);
            Assert.Equal(1, _repository.GetCalls);
            Assert.Equal("https://example.com/db", _cache.GetStoredUrl("code1"));
        }

        [Fact]
        public async Task Execute_CacheMissAndNoLink_ReturnsNullAndMarksNotFound()
        {
            string? url = await _useCase.ExecuteAsync("code1");

            Assert.Null(url);
            Assert.True(_cache.IsMarkedNotFound("code1"));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Execute_CacheUnavailable_UsesDatabaseWithoutWritingCache(bool linkExists)
        {
            _cache.IsUnavailable = true;

            if (linkExists)
            {
                _repository.Seed(new ShortUrl(1, "code1", "https://example.com/db", Now));
            }

            string? url = await _useCase.ExecuteAsync("code1");

            Assert.Equal(linkExists ? "https://example.com/db" : null, url);
            Assert.Equal(1, _repository.GetCalls);
            Assert.Equal(0, _cache.WriteCalls);
        }

        [Fact]
        public async Task Execute_LinkFound_RecordsOneClick()
        {
            await _cache.SetAsync("code1", "https://example.com/cached");

            await _useCase.ExecuteAsync("code1");

            ClickEvent click = Assert.Single(_clicks.Events);
            Assert.Equal("code1", click.ShortCode);
            Assert.Equal(Now, click.OccurredAt);
            Assert.NotEqual(Guid.Empty, click.EventId);
        }

        [Fact]
        public async Task Execute_TwoClicks_HaveDifferentEventIds()
        {
            await _cache.SetAsync("code1", "https://example.com/cached");

            await _useCase.ExecuteAsync("code1");
            await _useCase.ExecuteAsync("code1");

            Assert.Equal(2, _clicks.Events.Select(click => click.EventId).Distinct().Count());
        }

        [Theory]
        [InlineData("not-a-code")]
        [InlineData("code1")]
        public async Task Execute_LinkNotFound_RecordsNoClick(string shortCode)
        {
            await _useCase.ExecuteAsync(shortCode);

            Assert.Empty(_clicks.Events);
        }

        [Fact]
        public async Task Execute_SecondAccess_DoesNotQueryDatabase()
        {
            _repository.Seed(new ShortUrl(1, "code1", "https://example.com/db", Now));

            await _useCase.ExecuteAsync("code1");
            await _useCase.ExecuteAsync("code1");

            Assert.Equal(1, _repository.GetCalls);
        }
    }
}