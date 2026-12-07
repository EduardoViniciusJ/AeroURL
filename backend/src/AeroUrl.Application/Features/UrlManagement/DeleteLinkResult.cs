namespace AeroUrl.Application.Features.UrlManagement
{
    public enum DeleteLinkResult
    {
        Deleted,

        // Does not exist, is anonymous or belongs to someone else: the caller answers all the same way.
        NotFound,

        // Redis did not confirm the removal; nothing was deleted, so the client can try again.
        CacheUnavailable
    }
}