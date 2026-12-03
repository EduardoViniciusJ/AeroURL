using AeroUrl.Domain.Rules;

namespace AeroUrl.UnitTests.Rules
{
    public class UrlRulesTests
    {
        [Theory]
        [InlineData("http://example.com")]
        [InlineData("https://example.com")]
        [InlineData("https://example.com/search?q=url&page=2#top")]
        [InlineData("https://8.8.8.8/dns")]
        [InlineData("https://sub.example.com:8443/path")]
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

        // Validate: says which rule failed.

        [Theory]
        [InlineData("", UrlError.Empty)]
        [InlineData("example.com", UrlError.NotAbsolute)]
        [InlineData("ftp://example.com", UrlError.UnsupportedScheme)]
        [InlineData("https://example.com", UrlError.None)]
        public void Validate_Url_ReturnsExpectedError(string url, UrlError expected)
        {
            UrlError result = UrlRules.Validate(url);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void Validate_UrlAtMaxLength_ReturnsNone()
        {
            string url = BuildUrlWithLength(UrlRules.MaxLength);

            Assert.Equal(UrlError.None, UrlRules.Validate(url));
        }

        [Fact]
        public void Validate_UrlAboveMaxLength_ReturnsTooLong()
        {
            string url = BuildUrlWithLength(UrlRules.MaxLength + 1);

            Assert.Equal(UrlError.TooLong, UrlRules.Validate(url));
        }

        [Theory]
        [InlineData("https://google.com@evil.com")]
        [InlineData("https://user:password@example.com")]
        public void Validate_UrlWithCredentials_ReturnsHasCredentials(string url)
        {
            Assert.Equal(UrlError.HasCredentials, UrlRules.Validate(url));
        }

        [Theory]
        [InlineData("http://localhost:8080/admin")]
        [InlineData("http://LOCALHOST/")]
        [InlineData("http://app.localhost/")]
        [InlineData("http://127.0.0.1/")]
        [InlineData("http://127.10.20.30/")]
        [InlineData("http://0.0.0.0/")]
        [InlineData("http://10.0.0.5/")]
        [InlineData("http://172.16.0.1/")]
        [InlineData("http://172.31.255.255/")]
        [InlineData("http://192.168.0.1/")]
        [InlineData("http://169.254.169.254/")]
        [InlineData("http://[::1]/")]
        [InlineData("http://[fc00::1]/")]
        [InlineData("http://[fe80::1]/")]
        [InlineData("http://[::ffff:192.168.0.1]/")]
        [InlineData("http://2130706433/")]
        public void Validate_LocalOrPrivateAddress_ReturnsLocalAddress(string url)
        {
            Assert.Equal(UrlError.LocalAddress, UrlRules.Validate(url));
        }

        [Theory]
        [InlineData("http://172.15.0.1/")]
        [InlineData("http://172.32.0.1/")]
        [InlineData("http://192.169.0.1/")]
        public void Validate_PublicAddressNearPrivateRange_ReturnsNone(string url)
        {
            Assert.Equal(UrlError.None, UrlRules.Validate(url));
        }

        private static string BuildUrlWithLength(int length)
        {
            const string prefix = "https://example.com/";

            return prefix + new string('a', length - prefix.Length);
        }
    }
}