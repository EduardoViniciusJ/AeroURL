namespace AeroUrl.Core.Features.UrlShortening
{
    public interface IIdGenerator
    {
        Task<long> GetNextIdAsync();

        Task EnsureMinimumAsync(long minimum);
    }
}
