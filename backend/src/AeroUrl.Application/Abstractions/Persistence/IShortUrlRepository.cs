using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Abstractions.Persistence
{
    public interface IShortUrlRepository
    {
        // Throws DuplicateShortCodeException when the id or the code is already stored.
        Task AddAsync(ShortUrl shortUrl);

        Task<ShortUrl?> GetByShortCodeAsync(string shortCode);

        // Highest stored id, or 0 when there is no link. Used to fix the Redis counter.
        Task<long> GetMaxIdAsync();
    }
}