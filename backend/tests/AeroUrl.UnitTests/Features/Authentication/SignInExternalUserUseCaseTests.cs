using AeroUrl.Application.Features.Authentication;
using AeroUrl.Domain.Entities;
using AeroUrl.UnitTests.Fakes;

namespace AeroUrl.UnitTests.Features.Authentication
{
    public class SignInExternalUserUseCaseTests
    {
        private static readonly DateTimeOffset Now =
            new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeUserRepository _repository = new FakeUserRepository();

        private readonly SignInExternalUserUseCase _useCase;

        public SignInExternalUserUseCaseTests()
        {
            _useCase = new SignInExternalUserUseCase(_repository, new FixedTimeProvider(Now));
        }

        [Fact]
        public async Task Execute_FirstLogin_CreatesUserWithTheLogin()
        {
            User user = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", "Ana");

            Assert.Equal("Ana", user.DisplayName);
            Assert.Equal(Now, user.CreatedAt);
            UserLogin login = Assert.Single(user.Logins);
            Assert.Equal(LoginProvider.GitHub, login.Provider);
            Assert.Equal("1001", login.ProviderUserId);
        }

        [Fact]
        public async Task Execute_SecondLogin_ReturnsTheSameUserWithoutSaving()
        {
            User first = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", "Ana");
            User second = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", "Ana");

            Assert.Equal(first.Id, second.Id);
            Assert.Equal(1, _repository.AddCalls);
        }

        [Fact]
        public async Task Execute_SameIdAtOtherProvider_IsASeparateAccount()
        {
            User gitHub = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", "Ana");
            User google = await _useCase.ExecuteAsync(LoginProvider.Google, "1001", "Ana");

            Assert.NotEqual(gitHub.Id, google.Id);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task Execute_NoName_UsesFallback(string? displayName)
        {
            User user = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", displayName);

            Assert.Equal(SignInExternalUserUseCase.FallbackDisplayName, user.DisplayName);
        }

        [Fact]
        public async Task Execute_LongName_IsTrimmedAndCut()
        {
            User user = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", "  " + new string('a', 150) + "  ");

            Assert.Equal(User.MaxDisplayNameLength, user.DisplayName.Length);
        }

        [Fact]
        public async Task Execute_SameFirstLoginAtTheSameTime_ReturnsTheUserSavedByTheOtherRequest()
        {
            User other = new User("Ana", Now);
            other.AddLogin(LoginProvider.GitHub, "1001");
            _repository.SavedByAnotherRequest = other;

            User user = await _useCase.ExecuteAsync(LoginProvider.GitHub, "1001", "Ana");

            Assert.Same(other, user);
            Assert.Single(_repository.Users);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public async Task Execute_EmptyProviderUserId_Throws(string providerUserId)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _useCase.ExecuteAsync(LoginProvider.GitHub, providerUserId, "Ana"));
        }
    }
}