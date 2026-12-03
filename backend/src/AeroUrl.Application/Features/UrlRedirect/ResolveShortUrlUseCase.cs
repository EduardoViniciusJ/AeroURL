using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.UrlRedirect
{
    // Use case: finds the original URL of a short code, as fast as possible (T20).
    public class ResolveShortUrlUseCase
    {
        private readonly IShortCodeEncoder _encoder;

        private readonly IUrlCache _cache;

        private readonly IShortUrlRepository _repository;

        public ResolveShortUrlUseCase(IShortCodeEncoder encoder, IUrlCache cache, IShortUrlRepository repository)
        {
            _encoder = encoder;
            _cache = cache;
            _repository = repository;
        }

        // Returns the original URL, or null when the link does not exist.
        public async Task<string?> ExecuteAsync(string shortCode)
        {
            // 1. A code we could never have generated: no Redis, no database.
            if (!IsWellFormed(shortCode))
            {
                return null;
            }

            // 2. Cache first.
            UrlCacheLookup lookup = await _cache.GetAsync(shortCode);

            if (lookup.Status == UrlCacheStatus.Found)
            {
                return lookup.OriginalUrl;
            }

            if (lookup.Status == UrlCacheStatus.NotFound)
            {
                return null;
            }

            // 3. Cache miss or cache unavailable: the database is the source of truth.
            ShortUrl? shortUrl = await _repository.GetByShortCodeAsync(shortCode);

            // The cache just failed: writing to it would only add another timeout to the click.
            bool canWriteCache = lookup.Status == UrlCacheStatus.Miss;

            if (shortUrl is null)
            {
                if (canWriteCache)
                {
                    await _cache.SetNotFoundAsync(shortCode);
                }

                return null;
            }

            if (canWriteCache)
            {
                await _cache.SetAsync(shortCode, shortUrl.OriginalUrl);
            }

            return shortUrl.OriginalUrl;
        }

        private bool IsWellFormed(string shortCode)
        {
            return !string.IsNullOrEmpty(shortCode)
                && shortCode.Length <= ShortUrl.MaxShortCodeLength
                && _encoder.TryDecode(shortCode, out _);
        }
    }
}