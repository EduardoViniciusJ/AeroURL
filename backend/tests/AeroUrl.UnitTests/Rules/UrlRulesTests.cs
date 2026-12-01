using AeroUrl.Core.Rules;

namespace AeroUrl.UnitTests.Rules
{
    public class UrlRulesTests
    {
        [Theory]
        [InlineData("http://example.com")]
        [InlineData("https://example.com")]
        [InlineData("https://example.com/search?q=url&page=2#top")]
        public void IsValid_HttpOrHttpsUrl_ReturnsTrue(string url)
        {
            bool result = UrlRules.IsValid(url);

            Assert.True(result);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void IsValid_EmptyText_ReturnsFalse(string url)
        {
            bool result = UrlRules.IsValid(url);

            Assert.False(result);
        }

        [Theory]
        [InlineData("example.com")]
        [InlineData("/page")]
        [InlineData("http://")]
        public void IsValid_IncompleteAddress_ReturnsFalse(string url)
        {
            bool result = UrlRules.IsValid(url);

            Assert.False(result);
        }

        [Theory]
        [InlineData("javascript:alert(1)")]
        [InlineData("file:///c:/secret.txt")]
        [InlineData("ftp://example.com")]
        [InlineData("mailto:someone@example.com")]
        public void IsValid_OtherScheme_ReturnsFalse(string url)
        {
            bool result = UrlRules.IsValid(url);

            Assert.False(result);
        }
    }
}