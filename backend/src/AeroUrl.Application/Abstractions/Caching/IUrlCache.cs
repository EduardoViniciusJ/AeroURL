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

        // True when the key is surely gone; false when the cache is down or slow (nothing is thrown).
        // Deleting a link needs this answer: a key left behind would keep redirecting for hours (T29).
        Task<bool> RemoveAsync(string shortCode);
    }
}