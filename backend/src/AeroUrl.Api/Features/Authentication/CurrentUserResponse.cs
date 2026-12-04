namespace AeroUrl.Api.Features.Authentication
{
    // Without the internal id: the front end only needs to show who is logged in.
    public record CurrentUserResponse(string DisplayName, string Provider);
}