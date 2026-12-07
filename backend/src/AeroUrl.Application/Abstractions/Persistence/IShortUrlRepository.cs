using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Abstractions.Persistence
{
    public interface IShortUrlRepository
    {
        // Throws DuplicateShortCodeException when the id or the code is already stored.
        Task AddAsync(ShortUrl shortUrl);

        Task<ShortUrl?> GetByShortCodeAsync(string shortCode);

        // The link only when it belongs to this owner; the owner is checked in the same query (T25).
        Task<ShortUrl?> GetByShortCodeAndOwnerAsync(string shortCode, long ownerId);

        // The owner's links, newest first, with id below beforeId when it is given (T29).
        Task<IReadOnlyList<ShortUrl>> ListByOwnerAsync(long ownerId, long? beforeId, int count);

        // Deletes the link only when it belongs to this owner, in one statement. False when nothing was deleted.
        Task<bool> DeleteByShortCodeAndOwnerAsync(string shortCode, long ownerId);

        // Highest stored id, or 0 when there is no link. Used to fix the Redis counter.
        Task<long> GetMaxIdAsync();
    }
}