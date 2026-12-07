using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace AeroUrl.Infrastructure.Persistence
{
    public class ShortUrlRepository : IShortUrlRepository
    {
        private readonly AeroUrlDbContext _context;

        public ShortUrlRepository(AeroUrlDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(ShortUrl shortUrl)
        {
            _context.ShortUrls.Add(shortUrl);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsDuplicate(exception))
            {
                // EF keeps the failed link tracked; without this, the next save would try to insert it again.
                _context.Entry(shortUrl).State = EntityState.Detached;

                // Translates the EF Core error into an Application exception, so the use case never knows about EF.
                throw new DuplicateShortCodeException(shortUrl.ShortCode, exception);
            }
        }

        // Read-only lookup: AsNoTracking skips EF change tracking.
        public async Task<ShortUrl?> GetByShortCodeAsync(string shortCode)
        {
            return await _context.ShortUrls
                .AsNoTracking()
                .SingleOrDefaultAsync(shortUrl => shortUrl.ShortCode == shortCode);
        }

        // One query with both filters: "not yours" and "does not exist" give the same answer (T25).
        public async Task<ShortUrl?> GetByShortCodeAndOwnerAsync(string shortCode, long ownerId)
        {
            return await _context.ShortUrls
                .AsNoTracking()
                .SingleOrDefaultAsync(shortUrl => shortUrl.ShortCode == shortCode && shortUrl.OwnerId == ownerId);
        }

        // Ids only grow, so "newest first" is "highest id first"; ix_short_urls_owner_id_id serves it in order.
        public async Task<IReadOnlyList<ShortUrl>> ListByOwnerAsync(long ownerId, long? beforeId, int count)
        {
            IQueryable<ShortUrl> query = _context.ShortUrls
                .AsNoTracking()
                .Where(shortUrl => shortUrl.OwnerId == ownerId);

            if (beforeId is not null)
            {
                query = query.Where(shortUrl => shortUrl.Id < beforeId.Value);
            }

            return await query
                .OrderByDescending(shortUrl => shortUrl.Id)
                .Take(count)
                .ToListAsync();
        }

        // A single DELETE with both filters: someone else's link is simply not matched.
        public async Task<bool> DeleteByShortCodeAndOwnerAsync(string shortCode, long ownerId)
        {
            int deleted = await _context.ShortUrls
                .Where(shortUrl => shortUrl.ShortCode == shortCode && shortUrl.OwnerId == ownerId)
                .ExecuteDeleteAsync();

            return deleted > 0;
        }

        public async Task<long> GetMaxIdAsync()
        {
            // The cast to long? makes MAX return null on an empty table instead of throwing.
            long? maxId = await _context.ShortUrls.MaxAsync(shortUrl => (long?)shortUrl.Id);

            return maxId ?? 0;
        }

        // A repeated id hits pk_short_urls; a repeated code hits ix_short_urls_short_code.
        private static bool IsDuplicate(DbUpdateException exception)
        {
            return exception.InnerException is PostgresException postgresError
                && postgresError.SqlState == PostgresErrorCodes.UniqueViolation;
        }
    }
}