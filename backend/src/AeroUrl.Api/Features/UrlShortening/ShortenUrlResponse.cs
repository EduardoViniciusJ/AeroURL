namespace AeroUrl.Api.Features.UrlShortening
{
    // The internal id is never returned: it would reveal the order that Sqids hides.
    public record ShortenUrlResponse(string ShortCode, string ShortUrl, string OriginalUrl, DateTimeOffset CreatedAt);
}