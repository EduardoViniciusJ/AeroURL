namespace AeroUrl.Infrastructure.Cache
{
    public class UrlCacheOptions
    {
        public const string SectionName = "UrlCache";

        // Format in appsettings.json: "d.hh:mm:ss" (1.00:00:00 = 24 hours).
        public TimeSpan TimeToLive { get; set; }

        // How long a "not found" mark lives (T20: 1 minute).
        public TimeSpan NotFoundTimeToLive { get; set; }

        // Longest wait for one cache operation before giving up on the cache (T20: 500 ms).
        public TimeSpan OperationTimeout { get; set; }
    }
}