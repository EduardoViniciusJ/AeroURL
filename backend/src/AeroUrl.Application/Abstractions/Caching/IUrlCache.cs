namespace AeroUrl.Application.Abstractions.Caching
{
    // The cache is a shortcut, not the source of truth (T20).
    // No method throws when the cache is down or slow: reads return Unavailable and writes are skipped.
    public interface IUrlCache
    {
        // Found renews the time to live; NotFound keeps its short time to live.
        Task<UrlCacheLookup> GetAsync(string shortCode);

        // Stores the URL. Also replaces a "not found" mark for the same code.
        Task SetAsync(string shortCode, string originalUrl);

        // Remembers for a short time that the code does not exist.
        Task SetNotFoundAsync(string shortCode);

        Task RemoveAsync(string shortCode);
    }
}