using AeroUrl.Api.Features.Authentication;

namespace AeroUrl.UnitTests.Security
{
    public class LocalReturnUrlTests
    {
        [Theory]
        [InlineData("/")]
        [InlineData("/links")]
        [InlineData("/links?page=2#top")]
        public void IsSafe_PageOfThisSite_ReturnsTrue(string returnUrl)
        {
            Assert.True(LocalReturnUrl.IsSafe(returnUrl));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("https://evil.example/")]
        [InlineData("//evil.example/")]
        [InlineData("/\\evil.example/")]
        [InlineData("evil.example")]
        [InlineData("javascript:alert(1)")]
        [InlineData("/page\r\nSet-Cookie: x=1")]
        public void IsSafe_AnotherSiteOrBrokenValue_ReturnsFalse(string? returnUrl)
        {
            Assert.False(LocalReturnUrl.IsSafe(returnUrl));
        }

        [Fact]
        public void IsSafe_TooLong_ReturnsFalse()
        {
            Assert.False(LocalReturnUrl.IsSafe("/" + new string('a', 2048)));
        }
    }
}