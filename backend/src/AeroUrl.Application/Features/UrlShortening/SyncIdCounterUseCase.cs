using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Abstractions.ShortCodes;

namespace AeroUrl.Application.Features.UrlShortening
{
    // Use case: makes sure the Redis counter is never behind the highest stored id (recovery A).
    public class SyncIdCounterUseCase
    {
        private readonly IShortUrlRepository _repository;

        private readonly IIdGenerator _idGenerator;

        public SyncIdCounterUseCase(IShortUrlRepository repository, IIdGenerator idGenerator)
        {
            _repository = repository;
            _idGenerator = idGenerator;
        }

        public async Task ExecuteAsync()
        {
            long maxId = await _repository.GetMaxIdAsync();

            // Raises the counter up to maxId; if it is already higher, nothing changes.
            await _idGenerator.EnsureMinimumAsync(maxId);
        }
    }
}