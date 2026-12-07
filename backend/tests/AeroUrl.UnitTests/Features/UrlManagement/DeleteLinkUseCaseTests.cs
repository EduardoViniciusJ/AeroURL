using AeroUrl.Application.Features.UrlManagement;
using AeroUrl.Domain.Entities;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlManagement
{
    public class DeleteLinkUseCaseTests
    {
        private const long OwnerId = 7;

        private const long OtherUserId = 8;

        private static readonly DateTimeOffset CreatedAt =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeShortUrlRepository _repository = new FakeShortUrlRepository();

        private readonly FakeUrlCache _cache = new FakeUrlCache();

        private readonly DeleteLinkUseCase _useCase;

        public DeleteLinkUseCaseTests()
        {
            _useCase = new DeleteLinkUseCase(new FakeShortCodeEncoder(), _repository, _cache);

            _repository.Seed(new ShortUrl(1, "code1", "https://example.com/owned", CreatedAt, OwnerId));
            _repository.Seed(new ShortUrl(2, "code2", "https://example.com/anonymous", CreatedAt));
        }

        [Fact]
        public async Task Execute_Owner_DeletesFromDatabaseAndCache()
        {
            await _cache.SetAsync("code1", "https://example.com/owned");

            DeleteLinkResult result = await _useCase.ExecuteAsync("code1", OwnerId);

            Assert.Equal(DeleteLinkResult.Deleted, result);
            Assert.DoesNotContain(_repository.Links, link => link.ShortCode == "code1");
            Assert.Null(_cache.GetStoredUrl("code1"));

            // Before and after the DELETE: the second one catches a redirect that cached the URL in between.
            Assert.Equal(2, _cache.RemoveCalls);
        }

        [Fact]
        public async Task Execute_OtherUsersLink_NotFoundAndNothingTouched()
        {
            await _cache.SetAsync("code1", "https://example.com/owned");

            DeleteLinkResult result = await _useCase.ExecuteAsync("code1", OtherUserId);

            Assert.Equal(DeleteLinkResult.NotFound, result);
            Assert.Contains(_repository.Links, link => link.ShortCode == "code1");
            Assert.Equal("https://example.com/owned", _cache.GetStoredUrl("code1"));
            Assert.Equal(0, _cache.RemoveCalls);
        }

        [Fact]
        public async Task Execute_AnonymousLink_NotFound()
        {
            DeleteLinkResult result = await _useCase.ExecuteAsync("code2", OwnerId);

            Assert.Equal(DeleteLinkResult.NotFound, result);
            Assert.Equal(2, _repository.Links.Count);
        }

        [Fact]
        public async Task Execute_Twice_SecondIsNotFound()
        {
            await _useCase.ExecuteAsync("code1", OwnerId);

            DeleteLinkResult second = await _useCase.ExecuteAsync("code1", OwnerId);

            Assert.Equal(DeleteLinkResult.NotFound, second);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-code")]
        [InlineData("code11111111111111111")]
        public async Task Execute_MalformedCode_NotFoundWithoutDatabase(string code)
        {
            DeleteLinkResult result = await _useCase.ExecuteAsync(code, OwnerId);

            Assert.Equal(DeleteLinkResult.NotFound, result);
            Assert.Equal(0, _repository.GetCalls);
        }

        [Fact]
        public async Task Execute_CacheDown_DeletesNothing()
        {
            _cache.IsUnavailable = true;

            DeleteLinkResult result = await _useCase.ExecuteAsync("code1", OwnerId);

            // A link gone from the database but still cached would keep redirecting: better to refuse.
            Assert.Equal(DeleteLinkResult.CacheUnavailable, result);
            Assert.Contains(_repository.Links, link => link.ShortCode == "code1");
            Assert.Equal(0, _repository.DeleteCalls);
        }
    }
}