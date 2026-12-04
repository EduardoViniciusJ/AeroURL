using System.Reflection;

using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;

namespace AeroUrl.UnitTests.Fakes
{
    // In-memory users with the same rule as the database: (provider, provider user id) is unique.
    public class FakeUserRepository : IUserRepository
    {
        private readonly List<User> _users = new List<User>();

        private long _nextId = 1;

        public int AddCalls { get; private set; }

        // Simulates another request saving the same login first: the next AddAsync stores it and then fails.
        public User? SavedByAnotherRequest { get; set; }

        public IReadOnlyList<User> Users
        {
            get { return _users; }
        }

        public Task<User?> FindByLoginAsync(LoginProvider provider, string providerUserId)
        {
            User? user = _users.FirstOrDefault(stored => stored.Logins.Any(
                login => login.Provider == provider && login.ProviderUserId == providerUserId));

            return Task.FromResult(user);
        }

        public Task AddAsync(User user)
        {
            AddCalls++;

            if (SavedByAnotherRequest is not null)
            {
                Store(SavedByAnotherRequest);
                SavedByAnotherRequest = null;

                throw new DuplicateUserLoginException(new InvalidOperationException("Fake unique violation."));
            }

            Store(user);

            return Task.CompletedTask;
        }

        // The database generates the id; here it is set by reflection, since Id has a private setter.
        private void Store(User user)
        {
            typeof(User).GetProperty(nameof(User.Id), BindingFlags.Public | BindingFlags.Instance)!
                .SetValue(user, _nextId++);

            _users.Add(user);
        }
    }
}