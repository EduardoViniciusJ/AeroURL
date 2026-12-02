using AeroUrl.Core.Entities;
using AeroUrl.Core.Features.UrlShortening;

using Microsoft.EntityFrameworkCore;

namespace AeroUrl.Infrastructure.Persistence
{
    public class ShortUrlRepository : IShortUrlRepository
    {
        private readonly AeroUrlDbContext _context;

        public ShortUrlRepository(AeroUrlDbContext context)
        {
            _context = context;
        }

        // A duplicate short code is not handled here: the DbUpdateException goes up to the caller (T18).
        public async Task AddAsync(ShortUrl shortUrl)
        {
            _context.ShortUrls.Add(shortUrl);
            await _context.SaveChangesAsync();
        }

        // Read-only lookup: AsNoTracking skips EF change tracking.
        public async Task<ShortUrl?> GetByShortCodeAsync(string shortCode)
        {
            return await _context.ShortUrls
                .AsNoTracking()
                .SingleOrDefaultAsync(shortUrl => shortUrl.ShortCode == shortCode);
        }
    }
}