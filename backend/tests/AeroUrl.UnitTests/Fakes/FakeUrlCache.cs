using AeroUrl.Application.Abstractions.Caching;

namespace AeroUrl.UnitTests.Fakes
{
    // In-memory cache with the same three answers as Redis: Found, NotFound, Miss.
    public class FakeUrlCache : IUrlCache
    {
        private const string NotFoundMark = "!not-found";

        private readonly Dictionary<string, string> _entries = new Dictionary<string, string>();

        public int GetCalls { get; private set; }

        public int WriteCalls { get; private set; }

        // When true, behaves like Redis down: reads say Unavailable.
        public bool IsUnavailable { get; set; }

        public Task<UrlCacheLookup> GetAsync(string shortCode)
        {
            GetCalls++;

            if (IsUnavailable)
            {
                return Task.FromResult(UrlCacheLookup.Unavailable());
            }

            if (!_entries.TryGetValue(shortCode, out string? value))
            {
                return Task.FromResult(UrlCacheLookup.Miss());
            }

            return Task.FromResult(value == NotFoundMark ? UrlCacheLookup.NotFound() : UrlCacheLookup.Found(value));
        }

        public Task SetAsync(string shortCode, string originalUrl)
        {
            WriteCalls++;
            _entries[shortCode] = originalUrl;

            return Task.CompletedTask;
        }

        public Task SetNotFoundAsync(string shortCode)
        {
            WriteCalls++;
            _entries[shortCode] = NotFoundMark;

            return Task.CompletedTask;
        }

        public int RemoveCalls { get; private set; }

        public Task<bool> RemoveAsync(string shortCode)
        {
            RemoveCalls++;

            if (IsUnavailable)
            {
                return Task.FromResult(false);
            }

            _entries.Remove(shortCode);

            return Task.FromResult(true);
        }

        public bool IsMarkedNotFound(string shortCode)
        {
            return _entries.TryGetValue(shortCode, out string? value) && value == NotFoundMark;
        }

        public string? GetStoredUrl(string shortCode)
        {
            return _entries.TryGetValue(shortCode, out string? value) && value != NotFoundMark ? value : null;
        }
    }
}