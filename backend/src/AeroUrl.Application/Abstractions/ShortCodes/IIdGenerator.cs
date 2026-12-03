namespace AeroUrl.Application.Abstractions.ShortCodes
{
    public interface IIdGenerator
    {
        Task<long> GetNextIdAsync();

        Task EnsureMinimumAsync(long minimum);
    }
}