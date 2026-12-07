using AeroUrl.Application.Features.UrlManagement;
using AeroUrl.Domain.Entities;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.UrlManagement
{
    public class ListMyLinksUseCaseTests
    {
        private const long OwnerId = 7;

        private const long OtherUserId = 8;

        private static readonly DateTimeOffset CreatedAt =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeShortUrlRepository _repository = new FakeShortUrlRepository();

        private readonly ListMyLinksUseCase _useCase;

        public ListMyLinksUseCaseTests()
        {
            // FakeShortCodeEncoder only accepts codes like "code42".
            _useCase = new ListMyLinksUseCase(new FakeShortCodeEncoder(), _repository);
        }

        [Fact]
        public async Task Execute_NoLinks_ReturnsEmptyLastPage()
        {
            ListMyLinksResult result = await _useCase.ExecuteAsync(OwnerId, null, 20);

            Assert.True(result.IsValid);
            Assert.Empty(result.Links);
            Assert.Null(result.NextCursor);
        }

        [Fact]
        public async Task Execute_OnlyOwnersLinksNewestFirst()
        {
            SeedOwned(1, 2, 3);
            _repository.Seed(new ShortUrl(4, "code4", "https://example.com/other", CreatedAt, OtherUserId));
            _repository.Seed(new ShortUrl(5, "code5", "https://example.com/anonymous", CreatedAt));

            ListMyLinksResult result = await _useCase.ExecuteAsync(OwnerId, null, 20);

            Assert.Equal(new[] { "code3", "code2", "code1" }, result.Links.Select(link => link.ShortCode));
            Assert.Null(result.NextCursor);
        }

        [Fact]
        public async Task Execute_MoreThanOnePage_FollowsCursorUntilTheEnd()
        {
            SeedOwned(1, 2, 3, 4, 5);

            ListMyLinksResult first = await _useCase.ExecuteAsync(OwnerId, null, 2);
            ListMyLinksResult second = await _useCase.ExecuteAsync(OwnerId, first.NextCursor, 2);
            ListMyLinksResult third = await _useCase.ExecuteAsync(OwnerId, second.NextCursor, 2);

            Assert.Equal(new[] { "code5", "code4" }, first.Links.Select(link => link.ShortCode));
            Assert.Equal("code4", first.NextCursor);
            Assert.Equal(new[] { "code3", "code2" }, second.Links.Select(link => link.ShortCode));
            Assert.Equal(new[] { "code1" }, third.Links.Select(link => link.ShortCode));
            Assert.Null(third.NextCursor);
        }

        [Fact]
        public async Task Execute_PageExactlyFull_HasNoNextCursor()
        {
            SeedOwned(1, 2);

            ListMyLinksResult result = await _useCase.ExecuteAsync(OwnerId, null, 2);

            Assert.Equal(2, result.Links.Count);
            Assert.Null(result.NextCursor);
        }

        [Fact]
        public async Task Execute_LinkCreatedWhileBrowsing_DoesNotShiftTheNextPage()
        {
            SeedOwned(1, 2, 3, 4);
            ListMyLinksResult first = await _useCase.ExecuteAsync(OwnerId, null, 2);

            SeedOwned(5);
            ListMyLinksResult second = await _useCase.ExecuteAsync(OwnerId, first.NextCursor, 2);

            // With ?page=2 the new link would push "code3" into the second page and repeat it.
            Assert.Equal(new[] { "code2", "code1" }, second.Links.Select(link => link.ShortCode));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(ListMyLinksUseCase.MaxPageSize + 1)]
        public async Task Execute_PageSizeOutOfRange_IsInvalid(int pageSize)
        {
            ListMyLinksResult result = await _useCase.ExecuteAsync(OwnerId, null, pageSize);

            Assert.False(result.IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-code")]
        [InlineData("code11111111111111111")]
        public async Task Execute_MalformedCursor_IsInvalid(string cursor)
        {
            ListMyLinksResult result = await _useCase.ExecuteAsync(OwnerId, cursor, 20);

            Assert.False(result.IsValid);
        }

        [Fact]
        public async Task Execute_InvalidOwner_IsInvalid()
        {
            ListMyLinksResult result = await _useCase.ExecuteAsync(0, null, 20);

            Assert.False(result.IsValid);
        }

        private void SeedOwned(params long[] ids)
        {
            foreach (long id in ids)
            {
                _repository.Seed(new ShortUrl(id, "code" + id, "https://example.com/" + id, CreatedAt, OwnerId));
            }
        }
    }
}