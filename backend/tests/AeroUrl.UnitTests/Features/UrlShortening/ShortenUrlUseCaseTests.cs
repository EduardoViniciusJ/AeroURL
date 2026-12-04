using AeroUrl.Application.Exceptions;
using AeroUrl.Application.Features.UrlShortening;
using AeroUrl.Domain.Entities;
using AeroUrl.Domain.Rules;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlShortening
{
    public class ShortenUrlUseCaseTests
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeIdGenerator _idGenerator = new FakeIdGenerator();

        private readonly FakeShortUrlRepository _repository = new FakeShortUrlRepository();

        private readonly FakeUrlCache _cache = new FakeUrlCache();

        private readonly ShortenUrlUseCase _useCase;

        public ShortenUrlUseCaseTests()
        {
            _useCase = new ShortenUrlUseCase(
                _idGenerator,
                new FakeShortCodeEncoder(),
                _repository,
                new FixedTimeProvider(Now),
                new ShortenUrlOptions(new Uri("https://aero.test")),
                _cache);
        }

        [Fact]
        public async Task Execute_ValidUrl_CreatesAndSavesLink()
        {
            ShortenUrlResult result = await _useCase.ExecuteAsync("https://example.com/page");

            Assert.True(result.IsSuccess);
            Assert.NotNull(result.ShortUrl);
            Assert.Equal(1, result.ShortUrl.Id);
            Assert.Equal("code1", result.ShortUrl.ShortCode);
            Assert.Equal("https://example.com/page", result.ShortUrl.OriginalUrl);
            Assert.Equal(Now, result.ShortUrl.CreatedAt);
            Assert.Single(_repository.Links);
        }

        [Fact]
        public async Task Execute_WithOwner_SavesTheOwner_WithoutOwner_StaysAnonymous()
        {
            await _useCase.ExecuteAsync("https://example.com/owned", 42);
            await _useCase.ExecuteAsync("https://example.com/anonymous");

            Assert.Equal(42, _repository.Links[0].OwnerId);
            Assert.Null(_repository.Links[1].OwnerId);
        }

        [Fact]
        public async Task Execute_ValidUrl_StoresLinkInCache()
        {
            ShortenUrlResult result = await _useCase.ExecuteAsync("https://example.com/page");

            Assert.Equal("https://example.com/page", _cache.GetStoredUrl(result.ShortUrl!.ShortCode));
        }

        [Fact]
        public async Task Execute_CodeMarkedNotFound_ReplacesMark()
        {
            await _cache.SetNotFoundAsync("code1");

            await _useCase.ExecuteAsync("https://example.com/page");

            Assert.False(_cache.IsMarkedNotFound("code1"));
            Assert.Equal("https://example.com/page", _cache.GetStoredUrl("code1"));
        }

        [Fact]
        public async Task Execute_UrlWithSpacesAtEdges_SavesTrimmedUrl()
        {
            ShortenUrlResult result = await _useCase.ExecuteAsync("  https://example.com/page \n");

            Assert.True(result.IsSuccess);
            Assert.Equal("https://example.com/page", result.ShortUrl!.OriginalUrl);
        }

        [Theory]
        [InlineData("not a url", UrlError.NotAbsolute)]
        [InlineData("ftp://example.com", UrlError.UnsupportedScheme)]
        [InlineData("http://localhost/admin", UrlError.LocalAddress)]
        public async Task Execute_InvalidUrl_ReturnsErrorWithoutUsingId(string url, UrlError expected)
        {
            ShortenUrlResult result = await _useCase.ExecuteAsync(url);

            Assert.False(result.IsSuccess);
            Assert.Equal(expected, result.Error);
            Assert.Null(result.ShortUrl);
            Assert.Equal(0, _idGenerator.Calls);
            Assert.Empty(_repository.Links);
        }

        [Theory]
        [InlineData("https://aero.test/abc123")]
        [InlineData("http://AERO.TEST/abc123")]
        [InlineData("https://www.aero.test/abc123")]
        [InlineData("https://aero.test./abc123")]
        public async Task Execute_OwnDomain_ReturnsOwnDomainWithoutUsingId(string url)
        {
            ShortenUrlResult result = await _useCase.ExecuteAsync(url);

            Assert.Equal(UrlError.OwnDomain, result.Error);
            Assert.Equal(0, _idGenerator.Calls);
        }

        [Theory]
        [InlineData("https://notaero.test/page")]
        [InlineData("https://aero.test.evil.com/page")]
        public async Task Execute_SimilarButDifferentDomain_IsAccepted(string url)
        {
            ShortenUrlResult result = await _useCase.ExecuteAsync(url);

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public async Task Execute_CounterBehindDatabase_RaisesCounterAndSaves()
        {
            // The database already has ids 1 to 3, but the counter restarted at 0.
            _repository.Seed(new ShortUrl(1, "code1", "https://example.com/1", Now));
            _repository.Seed(new ShortUrl(2, "code2", "https://example.com/2", Now));
            _repository.Seed(new ShortUrl(3, "code3", "https://example.com/3", Now));

            ShortenUrlResult result = await _useCase.ExecuteAsync("https://example.com/new");

            Assert.True(result.IsSuccess);
            Assert.Equal(4, result.ShortUrl!.Id);
            Assert.Equal(2, _repository.AddCalls);
        }

        [Fact]
        public async Task Execute_DuplicateTwice_ThrowsAfterSecondAttempt()
        {
            _repository.AlwaysDuplicate = true;

            await Assert.ThrowsAsync<DuplicateShortCodeException>(
                () => _useCase.ExecuteAsync("https://example.com"));

            Assert.Equal(2, _repository.AddCalls);
        }
    }
}