namespace AeroUrl.Api.Features.UrlShortening
{
    // Only the URL is accepted; any other JSON field is ignored, so nothing else can be set from outside.
    public record ShortenUrlRequest(string? Url);
}