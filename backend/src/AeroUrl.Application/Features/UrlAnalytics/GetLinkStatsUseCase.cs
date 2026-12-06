using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.UrlAnalytics
{
    // Use case: shows the owner how a link is being used (T25).
    public class GetLinkStatsUseCase
    {
        private readonly IShortCodeEncoder _encoder;

        private readonly IShortUrlRepository _repository;

        public GetLinkStatsUseCase(IShortCodeEncoder encoder, IShortUrlRepository repository)
        {
            _encoder = encoder;
            _repository = repository;
        }

        // Returns the link with its numbers, or null when it does not exist OR belongs to someone else.
        // The caller answers both cases the same way, so nobody learns which codes exist.
        public async Task<ShortUrl?> ExecuteAsync(string shortCode, long ownerId)
        {
            if (ownerId <= 0 || !IsWellFormed(shortCode))
            {
                return null;
            }

            return await _repository.GetByShortCodeAndOwnerAsync(shortCode, ownerId);
        }

        // A code we could never have generated does not reach the database.
        private bool IsWellFormed(string shortCode)
        {
            return !string.IsNullOrEmpty(shortCode)
                && shortCode.Length <= ShortUrl.MaxShortCodeLength
                && _encoder.TryDecode(shortCode, out _);
        }
    }
}