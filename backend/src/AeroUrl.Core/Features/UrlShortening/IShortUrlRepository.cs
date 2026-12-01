using AeroUrl.Core.Entities;

namespace AeroUrl.Core.Features.UrlShortening
{
    public interface IShortUrlRepository
    {
        Task AddAsync(ShortUrl shortUrl);

        Task<ShortUrl?> GetByShortCodeAsync(string shortCode);
    }
}