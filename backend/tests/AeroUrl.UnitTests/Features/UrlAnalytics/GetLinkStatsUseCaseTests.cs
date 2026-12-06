using AeroUrl.Application.Features.UrlAnalytics;
using AeroUrl.Domain.Entities;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlAnalytics
{
    public class GetLinkStatsUseCaseTests
    {
        private const long OwnerId = 7;

        private const long OtherUserId = 8;

        private static readonly DateTimeOffset CreatedAt =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeShortUrlRepository _repository = new FakeShortUrlRepository();

        private readonly GetLinkStatsUseCase _useCase;

        public GetLinkStatsUseCaseTests()
        {
            // FakeShortCodeEncoder only accepts codes like "code42".
            _useCase = new GetLinkStatsUseCase(new FakeShortCodeEncoder(), _repository);

            _repository.Seed(new ShortUrl(1, "code1", "https://example.com/owned", CreatedAt, OwnerId));
            _repository.Seed(new ShortUrl(2, "code2", "https://example.com/anonymous", CreatedAt));
        }

        [Fact]
        public async Task Execute_Owner_ReturnsTheLink()
        {
            ShortUrl? link = await _useCase.ExecuteAsync("code1", OwnerId);

            Assert.NotNull(link);
            Assert.Equal("code1", link.ShortCode);
        }

        [Fact]
        public async Task Execute_OtherUser_ReturnsNull()
        {
            ShortUrl? link = await _useCase.ExecuteAsync("code1", OtherUserId);

            Assert.Null(link);
        }

        [Fact]
        public async Task Execute_AnonymousLink_ReturnsNullForEveryone()
        {
            ShortUrl? link = await _useCase.ExecuteAsync("code2", OwnerId);

            Assert.Null(link);
        }

        [Fact]
        public async Task Execute_UnknownCode_ReturnsNull()
        {
            ShortUrl? link = await _useCase.ExecuteAsync("code99", OwnerId);

            Assert.Null(link);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-code")]
        [InlineData("code12345678901234")]
        public async Task Execute_MalformedCode_ReturnsNullWithoutDatabase(string shortCode)
        {
            ShortUrl? link = await _useCase.ExecuteAsync(shortCode, OwnerId);

            Assert.Null(link);
            Assert.Equal(0, _repository.GetCalls);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task Execute_InvalidOwnerId_ReturnsNullWithoutDatabase(long ownerId)
        {
            ShortUrl? link = await _useCase.ExecuteAsync("code1", ownerId);

            Assert.Null(link);
            Assert.Equal(0, _repository.GetCalls);
        }
    }
}