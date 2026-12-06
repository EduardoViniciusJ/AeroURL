namespace AeroUrl.Api.Features.UrlAnalytics
{
    // Without the internal id and the original URL: only the numbers the owner asked for (T25).
    // LastClickedAt is null while the link has no click.
    public record LinkStatsResponse(string ShortCode, long ClickCount, DateTimeOffset? LastClickedAt, DateTimeOffset CreatedAt);
}