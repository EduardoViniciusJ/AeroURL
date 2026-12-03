using AeroUrl.Application.Features.UrlShortening;

namespace AeroUrl.UnitTests.Features.UrlShortening
{
    public class ShortenUrlOptionsTests
    {
        [Theory]
        [InlineData("ftp://aero.test")]
        [InlineData("file:///c:/aero")]
        public void Constructor_NotHttp_Throws(string address)
        {
            Assert.Throws<ArgumentException>(() => new ShortenUrlOptions(new Uri(address)));
        }

        [Theory]
        [InlineData("https://aero.test", "https://aero.test/abc123")]
        [InlineData("https://aero.test/", "https://aero.test/abc123")]
        [InlineData("https://aero.test/s", "https://aero.test/s/abc123")]
        public void BuildShortUrl_JoinsBaseAndCode(string address, string expected)
        {
            ShortenUrlOptions options = new ShortenUrlOptions(new Uri(address));

            Assert.Equal(expected, options.BuildShortUrl("abc123").AbsoluteUri);
        }

        [Fact]
        public void PublicHost_RemovesTrailingDot()
        {
            ShortenUrlOptions options = new ShortenUrlOptions(new Uri("https://aero.test./"));

            Assert.Equal("aero.test", options.PublicHost);
        }
    }
}