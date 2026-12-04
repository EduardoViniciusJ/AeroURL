using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Features.Authentication
{
    // Called after Google or GitHub confirmed who the person is: finds the user or creates it (T15).
    public class SignInExternalUserUseCase
    {
        public const string FallbackDisplayName = "AeroURL user";

        private readonly IUserRepository _repository;

        private readonly TimeProvider _timeProvider;

        public SignInExternalUserUseCase(IUserRepository repository, TimeProvider timeProvider)
        {
            _repository = repository;
            _timeProvider = timeProvider;
        }

        public async Task<User> ExecuteAsync(LoginProvider provider, string providerUserId, string? displayName)
        {
            User? existing = await _repository.FindByLoginAsync(provider, providerUserId);

            if (existing is not null)
            {
                return existing;
            }

            // Separate accounts per provider: the e-mail is never used to join them (T15).
            User user = new User(CleanDisplayName(displayName), _timeProvider.GetUtcNow());
            user.AddLogin(provider, providerUserId);

            try
            {
                await _repository.AddAsync(user);

                return user;
            }
            catch (DuplicateUserLoginException)
            {
                // Two first logins at the same time: the other one won, so its user is used.
                return await _repository.FindByLoginAsync(provider, providerUserId)
                    ?? throw new InvalidOperationException("The login was saved but the user was not found.");
            }
        }

        // The name comes from outside: trimmed, cut to the column size, never empty.
        private static string CleanDisplayName(string? displayName)
        {
            string clean = displayName?.Trim() ?? string.Empty;

            if (clean.Length == 0)
            {
                return FallbackDisplayName;
            }

            return clean.Length > User.MaxDisplayNameLength
                ? clean.Substring(0, User.MaxDisplayNameLength).TrimEnd()
                : clean;
        }
    }
}