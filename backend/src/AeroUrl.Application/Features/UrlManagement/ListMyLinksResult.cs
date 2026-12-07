using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.UrlManagement
{
    // One page of the owner's links. NextCursor is null on the last page.
    // IsValid is false when the cursor or the page size was not accepted.
    public class ListMyLinksResult
    {
        private ListMyLinksResult(bool isValid, IReadOnlyList<ShortUrl> links, string? nextCursor)
        {
            IsValid = isValid;
            Links = links;
            NextCursor = nextCursor;
        }

        public bool IsValid { get; }

        public IReadOnlyList<ShortUrl> Links { get; }

        public string? NextCursor { get; }

        public static ListMyLinksResult Invalid()
        {
            return new ListMyLinksResult(false, Array.Empty<ShortUrl>(), null);
        }

        public static ListMyLinksResult Page(IReadOnlyList<ShortUrl> links, string? nextCursor)
        {
            return new ListMyLinksResult(true, links, nextCursor);
        }
    }
}