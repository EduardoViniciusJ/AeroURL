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

        public ShortenUrlUseCase(
            IIdGenerator idGenerator,
            IShortCodeEncoder encoder,
            IShortUrlRepository repository,
            TimeProvider timeProvider)
        {
            _idGenerator = idGenerator;
            _encoder = encoder;
            _repository = repository;
            _timeProvider = timeProvider;
        }

        public async Task<ShortenUrlResult> ExecuteAsync(string url)
        {
            // Only the edges are cleaned; the URL is stored exactly as sent (T17).
            string cleanUrl = url?.Trim() ?? string.Empty;

            UrlError error = UrlRules.Validate(cleanUrl);

            if (error != UrlError.None)
            {
                // Refused before asking Redis for an id, so no id is wasted.
                return ShortenUrlResult.Failure(error);
            }

            try
            {
                return await SaveNewAsync(cleanUrl);
            }
            catch (DuplicateShortCodeException)
            {
                // The Redis counter went back (recovery B): raise it to the highest stored id.
                await RecoverCounterAsync();
            }

            // Second and last attempt. A new collision goes up to the caller.
            return await SaveNewAsync(cleanUrl);
        }

        private async Task<ShortenUrlResult> SaveNewAsync(string originalUrl)
        {
            long id = await _idGenerator.GetNextIdAsync();
            string shortCode = _encoder.Encode(id);

            ShortUrl shortUrl = new ShortUrl(id, shortCode, originalUrl, _timeProvider.GetUtcNow());

            await _repository.AddAsync(shortUrl);

            return ShortenUrlResult.Success(shortUrl);
        }

        private async Task RecoverCounterAsync()
        {
            long maxId = await _repository.GetMaxIdAsync();

            await _idGenerator.EnsureMinimumAsync(maxId);
        }
    }
}