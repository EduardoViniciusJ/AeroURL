using AeroUrl.Domain.Entities;

namespace AeroUrl.Application.Abstractions.Persistence
{
    public interface IUserRepository
    {
        // The user who owns this provider account, or null on the first login.
        Task<User?> FindByLoginAsync(LoginProvider provider, string providerUserId);

        // Saves the user with its login. Throws DuplicateUserLoginException if the login was saved meanwhile.
        Task AddAsync(User user);
    }
}