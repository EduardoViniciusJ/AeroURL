namespace AeroUrl.Application.Abstractions.Caching
{
    // The four possible answers of the cache for one short code.
    public enum UrlCacheStatus
    {
        // The cache does not have the code (never stored or expired). Ask the database.
        Miss,

        // The cache failed or was too slow. Ask the database and do not try to write to the cache.
        Unavailable,

        // The cache has the original URL.
        Found,

        // The cache remembers that the code does not exist (negative cache).
        NotFound
    }

    public class UrlCacheLookup
    {
        private UrlCacheLookup(UrlCacheStatus status, string? originalUrl)
        {
            Status = status;
            OriginalUrl = originalUrl;
        }

        public UrlCacheStatus Status { get; }

        // Only set when Status is Found.
        public string? OriginalUrl { get; }

        public static UrlCacheLookup Miss()
        {
            return new UrlCacheLookup(UrlCacheStatus.Miss, null);
        }

        public static UrlCacheLookup Unavailable()
        {
            return new UrlCacheLookup(UrlCacheStatus.Unavailable, null);
        }

        public static UrlCacheLookup Found(string originalUrl)
        {
            return new UrlCacheLookup(UrlCacheStatus.Found, originalUrl);
        }

        public static UrlCacheLookup NotFound()
        {
            return new UrlCacheLookup(UrlCacheStatus.NotFound, null);
        }
    }
}