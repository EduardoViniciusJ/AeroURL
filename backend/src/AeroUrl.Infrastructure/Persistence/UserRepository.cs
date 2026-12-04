using AeroUrl.Application.Abstractions.Persistence;
using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace AeroUrl.Infrastructure.Persistence
{
    public class UserRepository : IUserRepository
    {
        private readonly AeroUrlDbContext _context;

        public UserRepository(AeroUrlDbContext context)
        {
            _context = context;
        }

        public async Task<User?> FindByLoginAsync(LoginProvider provider, string providerUserId)
        {
            return await _context.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(user => user.Logins.Any(
                    login => login.Provider == provider && login.ProviderUserId == providerUserId));
        }

        public async Task AddAsync(User user)
        {
            _context.Users.Add(user);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (IsDuplicateLogin(exception))
            {
                // Same as ShortUrlRepository: the failed user must not be saved again by a later SaveChanges.
                _context.Entry(user).State = EntityState.Detached;

                foreach (UserLogin login in user.Logins)
                {
                    _context.Entry(login).State = EntityState.Detached;
                }

                throw new DuplicateUserLoginException(exception);
            }
        }

        private static bool IsDuplicateLogin(DbUpdateException exception)
        {
            return exception.InnerException is PostgresException postgresError
                && postgresError.SqlState == PostgresErrorCodes.UniqueViolation
                && postgresError.ConstraintName == "ix_user_logins_provider_provider_user_id";
        }
    }
}