namespace AeroUrl.Api.Features.UrlManagement
{
    // NextCursor goes in ?after= to get the next page; it is null on the last page.
    public record MyLinksPageResponse(IReadOnlyList<MyLinkResponse> Items, string? NextCursor);
}