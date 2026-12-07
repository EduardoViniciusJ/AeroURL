namespace AeroUrl.Api.Features.UrlManagement
{
    // One link of the owner's list. The original URL is shown because the link is theirs; the internal id never is (T29).
    public record MyLinkResponse(
        string ShortCode,
        string ShortUrl,
        string OriginalUrl,
        long ClickCount,
        DateTimeOffset? LastClickedAt,
        DateTimeOffset CreatedAt);
}