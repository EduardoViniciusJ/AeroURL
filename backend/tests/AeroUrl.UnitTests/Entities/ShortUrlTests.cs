using AeroUrl.Domain.Entities;

namespace AeroUrl.UnitTests.Entities
{
    public class ShortUrlTests
    {
        private const string ValidCode = "k3G7Qa";

        private const string ValidUrl = "https://example.com";

        // Fixed date, so the test result never depends on the clock.
        private static readonly DateTimeOffset CreatedAt =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Constructor_WithoutOwner_IsAnonymous()
        {
            Assert.Null(new ShortUrl(1, ValidCode, ValidUrl, CreatedAt).OwnerId);
            Assert.Equal(42, new ShortUrl(1, ValidCode, ValidUrl, CreatedAt, 42).OwnerId);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_InvalidOwner_Throws(long ownerId)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShortUrl(1, ValidCode, ValidUrl, CreatedAt, ownerId));
        }

        [Fact]
        public void Constructor_ValidData_SetsProperties()
        {
            ShortUrl shortUrl = new ShortUrl(1, ValidCode, ValidUrl, CreatedAt);

            Assert.Equal(1, shortUrl.Id);
            Assert.Equal(ValidCode, shortUrl.ShortCode);
            Assert.Equal(ValidUrl, shortUrl.OriginalUrl);
            Assert.Equal(CreatedAt, shortUrl.CreatedAt);
        }

        [Fact]
        public void Constructor_NewLink_HasNoClicks()
        {
            ShortUrl shortUrl = new ShortUrl(1, ValidCode, ValidUrl, CreatedAt);

            Assert.Equal(0, shortUrl.ClickCount);
            Assert.Null(shortUrl.LastClickedAt);
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(-1L)]
        public void Constructor_IdNotPositive_ThrowsArgumentOutOfRange(long id)
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new ShortUrl(id, ValidCode, ValidUrl, CreatedAt));

            Assert.Equal("id", exception.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Constructor_EmptyShortCode_ThrowsArgumentException(string shortCode)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new ShortUrl(1, shortCode, ValidUrl, CreatedAt));

            Assert.Equal("shortCode", exception.ParamName);
        }

        [Theory]
        [InlineData("")]
        [InlineData("example.com")]
        [InlineData("ftp://example.com")]
        public void Constructor_InvalidUrl_ThrowsArgumentException(string originalUrl)
        {
            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new ShortUrl(1, ValidCode, originalUrl, CreatedAt));

            Assert.Equal("originalUrl", exception.ParamName);
        }

        [Fact]
        public void Constructor_DateNotUtc_ThrowsArgumentException()
        {
            DateTimeOffset localDate = new DateTimeOffset(2026, 1, 15, 9, 0, 0, TimeSpan.FromHours(-3));

            ArgumentException exception = Assert.Throws<ArgumentException>(
                () => new ShortUrl(1, ValidCode, ValidUrl, localDate));

            Assert.Equal("createdAt", exception.ParamName);
        }
    }
}