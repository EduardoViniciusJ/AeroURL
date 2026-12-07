using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;
using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.UrlManagement
{
    // Use case: lists the signed-in user's links, newest first, one page at a time (T29).
    public class ListMyLinksUseCase
    {
        public const int DefaultPageSize = 20;

        public const int MaxPageSize = 50;

        private readonly IShortCodeEncoder _encoder;

        private readonly IShortUrlRepository _repository;

        public ListMyLinksUseCase(IShortCodeEncoder encoder, IShortUrlRepository repository)
        {
            _encoder = encoder;
            _repository = repository;
        }

        // after: the short code of the last link already shown (the cursor); null for the first page.
        // The cursor is a short code, not the id: Sqids decodes it back, and the id never leaves the API.
        public async Task<ListMyLinksResult> ExecuteAsync(long ownerId, string? after, int pageSize)
        {
            if (ownerId <= 0 || pageSize < 1 || pageSize > MaxPageSize)
            {
                return ListMyLinksResult.Invalid();
            }

            long? beforeId = null;

            if (after is not null)
            {
                if (!TryReadCursor(after, out long cursorId))
                {
                    return ListMyLinksResult.Invalid();
                }

                beforeId = cursorId;
            }

            // One extra row tells whether there is a next page, without a COUNT query.
            IReadOnlyList<ShortUrl> rows = await _repository.ListByOwnerAsync(ownerId, beforeId, pageSize + 1);

            if (rows.Count <= pageSize)
            {
                return ListMyLinksResult.Page(rows, null);
            }

            List<ShortUrl> page = rows.Take(pageSize).ToList();

            return ListMyLinksResult.Page(page, page[page.Count - 1].ShortCode);
        }

        private bool TryReadCursor(string cursor, out long id)
        {
            id = 0;

            return cursor.Length > 0
                && cursor.Length <= ShortUrl.MaxShortCodeLength
                && _encoder.TryDecode(cursor, out id);
        }
    }
}