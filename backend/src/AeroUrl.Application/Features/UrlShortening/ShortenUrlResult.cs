using AeroUrl.Domain.Entities;
using AeroUrl.Domain.Rules;

namespace AeroUrl.Application.Features.UrlShortening
{
    // Either the created link or the reason the URL was refused. Never both.
    public class ShortenUrlResult
    {
        private ShortenUrlResult(ShortUrl? shortUrl, UrlError error)
        {
            ShortUrl = shortUrl;
            Error = error;
        }

        public ShortUrl? ShortUrl { get; }

        public UrlError Error { get; }

        public bool IsSuccess
        {
            get { return Error == UrlError.None; }
        }

        public static ShortenUrlResult Success(ShortUrl shortUrl)
        {
            return new ShortenUrlResult(shortUrl, UrlError.None);
        }

        public static ShortenUrlResult Failure(UrlError error)
        {
            return new ShortenUrlResult(null, error);
        }
    }
}