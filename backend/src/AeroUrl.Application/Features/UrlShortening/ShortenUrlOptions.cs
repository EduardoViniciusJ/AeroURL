namespace AeroUrl.Application.Features.UrlShortening
{
    // Public address of the shortener, e.g. https://aero.url/. Builds the short links and blocks loops.
    public class ShortenUrlOptions
    {
        public const string PublicBaseUrlKey = "PublicBaseUrl";

        public ShortenUrlOptions(Uri publicBaseUrl)
        {
            if (!publicBaseUrl.IsAbsoluteUri
                || (publicBaseUrl.Scheme != Uri.UriSchemeHttp && publicBaseUrl.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("The public base URL must be an absolute http or https address.", nameof(publicBaseUrl));
            }

            // The trailing slash makes new Uri(base, code) keep the whole path.
            string text = publicBaseUrl.AbsoluteUri;
            PublicBaseUrl = text.EndsWith('/') ? publicBaseUrl : new Uri(text + "/");
        }

        public Uri PublicBaseUrl { get; }

        public string PublicHost
        {
            get { return PublicBaseUrl.DnsSafeHost.TrimEnd('.'); }
        }

        public Uri BuildShortUrl(string shortCode)
        {
            return new Uri(PublicBaseUrl, Uri.EscapeDataString(shortCode));
        }
    }
}