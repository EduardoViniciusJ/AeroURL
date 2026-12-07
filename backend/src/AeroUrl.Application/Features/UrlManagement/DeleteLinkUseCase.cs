using AeroUrl.Application.Abstractions.Caching;
using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.UrlManagement
{
    // Use case: the owner deletes one of their links for good (T29).
    public class DeleteLinkUseCase
    {
        private readonly IShortCodeEncoder _encoder;

        private readonly IShortUrlRepository _repository;

        private readonly IUrlCache _cache;

        public DeleteLinkUseCase(IShortCodeEncoder encoder, IShortUrlRepository repository, IUrlCache cache)
        {
            _encoder = encoder;
            _repository = repository;
            _cache = cache;
        }

        public async Task<DeleteLinkResult> ExecuteAsync(string shortCode, long ownerId)
        {
            if (ownerId <= 0 || !IsWellFormed(shortCode))
            {
                return DeleteLinkResult.NotFound;
            }

            // Someone else's code never touches the cache.
            ShortUrl? shortUrl = await _repository.GetByShortCodeAndOwnerAsync(shortCode, ownerId);

            if (shortUrl is null)
            {
                return DeleteLinkResult.NotFound;
            }

            // 1. Cache first: if Redis cannot confirm, stop before deleting.
            //    A link gone from the database but still in Redis would keep redirecting for up to 24 h.
            if (!await _cache.RemoveAsync(shortCode))
            {
                return DeleteLinkResult.CacheUnavailable;
            }

            // 2. The owner is checked again inside the DELETE itself.
            if (!await _repository.DeleteByShortCodeAndOwnerAsync(shortCode, ownerId))
            {
                return DeleteLinkResult.NotFound;
            }

            // 3. Again: a redirect that read the database before step 2 may have cached the URL in between.
            await _cache.RemoveAsync(shortCode);

            return DeleteLinkResult.Deleted;
        }

        private bool IsWellFormed(string shortCode)
        {
            return !string.IsNullOrEmpty(shortCode)
                && shortCode.Length <= ShortUrl.MaxShortCodeLength
                && _encoder.TryDecode(shortCode, out _);
        }
    }
}