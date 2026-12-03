namespace AeroUrl.Application.Abstractions.Caching
{
    public interface IUrlCache
    {
        // Returns the original URL, or null when the code is not cached. Renews the time to live.
        Task<string?> GetAsync(string shortCode);

        Task SetAsync(string shortCode, string originalUrl);

        Task RemoveAsync(string shortCode);
    }
}