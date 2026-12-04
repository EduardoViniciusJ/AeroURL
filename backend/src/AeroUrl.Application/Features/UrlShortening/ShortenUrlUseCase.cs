using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;
using AeroUrl.Domain.Rules;

namespace AeroUrl.Application.Features.UrlShortening
{
    // Use case: turns a long URL into a stored short link.
    public class ShortenUrlUseCase
    {
        private readonly IIdGenerator _idGenerator;

        private readonly IShortCodeEncoder _encoder;

        private readonly IShortUrlRepository _repository;

        private readonly TimeProvider _timeProvider;

        private readonly ShortenUrlOptions _options;

        private readonly IUrlCache _cache;

        public ShortenUrlUseCase(
            IIdGenerator idGenerator,
            IShortCodeEncoder encoder,
            IShortUrlRepository repository,
            TimeProvider timeProvider,
            ShortenUrlOptions options,
            IUrlCache cache)
        {
            _idGenerator = idGenerator;
            _encoder = encoder;
            _repository = repository;
            _timeProvider = timeProvider;
            _options = options;
            _cache = cache;
        }

        // ownerId: the logged-in user, or null for an anonymous link (T16).
        public async Task<ShortenUrlResult> ExecuteAsync(string url, long? ownerId = null)
        {
            // Only the edges are cleaned; the URL is stored exactly as sent (T17).
            string cleanUrl = url?.Trim() ?? string.Empty;

            UrlError error = UrlRules.Validate(cleanUrl);

            if (error == UrlError.None && IsOwnDomain(cleanUrl))
            {
                // A short link to the shortener itself would redirect in a loop.
                error = UrlError.OwnDomain;
            }

            if (error != UrlError.None)
            {
                // Refused before asking Redis for an id, so no id is wasted.
                return ShortenUrlResult.Failure(error);
            }

            try
            {
                return await SaveNewAsync(cleanUrl, ownerId);
            }
            catch (DuplicateShortCodeException)
            {
                // The Redis counter went back (recovery B): raise it to the highest stored id.
                await RecoverCounterAsync();
            }

            // Second and last attempt. A new collision goes up to the caller.
            return await SaveNewAsync(cleanUrl, ownerId);
        }

        private async Task<ShortenUrlResult> SaveNewAsync(string originalUrl, long? ownerId)
        {
            long id = await _idGenerator.GetNextIdAsync();
            string shortCode = _encoder.Encode(id);

            ShortUrl shortUrl = new ShortUrl(id, shortCode, originalUrl, _timeProvider.GetUtcNow(), ownerId);

            await _repository.AddAsync(shortUrl);

            // The first click is already a cache hit, and an old "not found" mark is replaced (T20).
            // The cache never throws: if Redis fails, the link is still created.
            await _cache.SetAsync(shortCode, originalUrl);

            return ShortenUrlResult.Success(shortUrl);
        }

        private bool IsOwnDomain(string url)
        {
            // Validate already confirmed the URL is absolute.
            string host = new Uri(url).DnsSafeHost.TrimEnd('.');
            string publicHost = _options.PublicHost;

            return host.Equals(publicHost, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith("." + publicHost, StringComparison.OrdinalIgnoreCase);
        }

        private async Task RecoverCounterAsync()
        {
            long maxId = await _repository.GetMaxIdAsync();

            await _idGenerator.EnsureMinimumAsync(maxId);
        }
    }
}