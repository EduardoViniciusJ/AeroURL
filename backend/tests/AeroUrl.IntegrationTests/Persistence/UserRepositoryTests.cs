using AeroUrl.Application.Exceptions;
using AeroUrl.Domain.Entities;
using AeroUrl.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace AeroUrl.IntegrationTests.Persistence
{
    public class UserRepositoryTests : IClassFixture<PostgresFixture>, IAsyncLifetime
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly PostgresFixture _fixture;

        public UserRepositoryTests(PostgresFixture fixture)
        {
            _fixture = fixture;
        }

        public async Task InitializeAsync()
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                await context.ShortUrls.ExecuteDeleteAsync();
                await context.Users.ExecuteDeleteAsync();
            }
        }

        public Task DisposeAsync()
        {
            return Task.CompletedTask;
        }

        [Fact]
        public async Task Add_ThenFindByLogin_ReturnsTheUserWithGeneratedId()
        {
            await AddAsync(NewUser("Ana", LoginProvider.GitHub, "1001"));

            User? found = await FindAsync(LoginProvider.GitHub, "1001");

            Assert.NotNull(found);
            Assert.True(found.Id > 0);
            Assert.Equal("Ana", found.DisplayName);
        }

        [Fact]
        public async Task FindByLogin_SameIdAtOtherProvider_ReturnsNull()
        {
            await AddAsync(NewUser("Ana", LoginProvider.GitHub, "1001"));

            Assert.Null(await FindAsync(LoginProvider.Google, "1001"));
        }

        [Fact]
        public async Task Add_SameLoginTwice_ThrowsDuplicateUserLogin()
        {
            await AddAsync(NewUser("Ana", LoginProvider.GitHub, "1001"));

            await Assert.ThrowsAsync<DuplicateUserLoginException>(
                () => AddAsync(NewUser("Other", LoginProvider.GitHub, "1001")));
        }

        [Fact]
        public async Task Provider_IsStoredAsLowercaseText()
        {
            await AddAsync(NewUser("Ana", LoginProvider.GitHub, "1001"));

            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                string provider = await context.Database
                    .SqlQuery<string>($"SELECT provider AS \"Value\" FROM user_logins")
                    .SingleAsync();

                Assert.Equal("github", provider);
            }
        }

        [Fact]
        public async Task DeleteUser_KeepsTheLinksWithoutOwner()
        {
            User user = NewUser("Ana", LoginProvider.GitHub, "1001");
            await AddAsync(user);

            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                context.ShortUrls.Add(new ShortUrl(1, "abc123", "https://example.com", Now, user.Id));
                await context.SaveChangesAsync();

                await context.Users.Where(stored => stored.Id == user.Id).ExecuteDeleteAsync();

                ShortUrl link = await context.ShortUrls.AsNoTracking().SingleAsync();
                Assert.Null(link.OwnerId);
            }
        }

        private async Task AddAsync(User user)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                await new UserRepository(context).AddAsync(user);
            }
        }

        private async Task<User?> FindAsync(LoginProvider provider, string providerUserId)
        {
            using (AeroUrlDbContext context = _fixture.CreateContext())
            {
                return await new UserRepository(context).FindByLoginAsync(provider, providerUserId);
            }
        }

        private static User NewUser(string name, LoginProvider provider, string providerUserId)
        {
            User user = new User(name, Now);
            user.AddLogin(provider, providerUserId);

            return user;
        }
    }
}