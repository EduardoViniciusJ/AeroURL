namespace AeroUrl.Infrastructure.Cache
{
    public class UrlCacheOptions
    {
        public const string SectionName = "UrlCache";

        // Format in appsettings.json: "d.hh:mm:ss" (1.00:00:00 = 24 hours).
        public TimeSpan TimeToLive { get; set; }
    }
}