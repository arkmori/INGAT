using Ingat.Application.Interfaces;
using Ingat.Application.Services;
using Ingat.Domain.Entities;
using Xunit;

namespace Ingat.Application.Tests.Services;

public class AccountServiceTests
{
    private sealed class FakeAccountRepository : IAccountRepository
    {
        public Dictionary<string, UserAccount> Accounts { get; } = new();

        public Task<UserAccount?> FindByNormalizedUsernameAsync(string normalizedUsername,
            CancellationToken cancellationToken = default)
        {
            Accounts.TryGetValue(normalizedUsername, out var account);
            return Task.FromResult<UserAccount?>(account);
        }

        public Task<bool> AddAsync(UserAccount account, CancellationToken cancellationToken = default) =>
            Task.FromResult(Accounts.TryAdd(account.NormalizedUsername, account));

        public Task<bool> CompleteLoginPhishingTutorialAsync(Guid accountId,
            CancellationToken cancellationToken = default)
        {
            var account = Accounts.Values.FirstOrDefault(candidate => candidate.Id == accountId);
            if (account is null) return Task.FromResult(false);

            account.CompleteLoginPhishingTutorial();
            return Task.FromResult(true);
        }
    }

    private static (AccountService Service, FakeAccountRepository Repository) Create()
    {
        var repository = new FakeAccountRepository();
        return (new AccountService(repository, new Pbkdf2PasswordHasher(1000)), repository);
    }

    [Fact]
    public async Task CreateAccount_Succeeds_AndStoresOnlyAHash()
    {
        var (service, repository) = Create();

        var result = await service.CreateAccountAsync("Agent_One", "Secret123!", "Secret123!");

        Assert.True(result.Succeeded);
        Assert.Equal("Agent_One", result.Account!.Username);

        var stored = Assert.Single(repository.Accounts.Values);
        Assert.Equal("AGENT_ONE", stored.NormalizedUsername);
        Assert.NotEqual("Secret123!", stored.PasswordHash);
        Assert.DoesNotContain("Secret123", stored.PasswordHash);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("has space")]
    [InlineData("bad-name!")]
    [InlineData("this_name_is_way_too_long")]
    [InlineData("")]
    public async Task CreateAccount_RejectsInvalidUserNames(string username)
    {
        var (service, repository) = Create();

        var result = await service.CreateAccountAsync(username, "Secret123!", "Secret123!");

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Error);
        Assert.Empty(repository.Accounts);
    }

    [Fact]
    public async Task CreateAccount_RejectsPasswordsThatAreTooShort()
    {
        var (service, repository) = Create();

        var result = await service.CreateAccountAsync("agent_one", "Sh0rt!", "Sh0rt!");

        Assert.False(result.Succeeded);
        Assert.Equal("Password must be 8 to 64 characters.", result.Error);
        Assert.Empty(repository.Accounts);
    }

    [Theory]
    [InlineData("secret123!")]
    [InlineData("Secret!!!!")]
    [InlineData("Secret1234")]
    [InlineData("Secret123 ")]
    [InlineData("password")]
    public async Task CreateAccount_RejectsWeakPasswords(string password)
    {
        var (service, repository) = Create();

        var result = await service.CreateAccountAsync("agent_one", password, password);

        Assert.False(result.Succeeded);
        Assert.StartsWith("Password needs", result.Error);
        Assert.Empty(repository.Accounts);
    }

    [Fact]
    public async Task CreateAccount_ListsEverythingMissingFromAWeakPassword()
    {
        var (service, _) = Create();

        var result = await service.CreateAccountAsync("agent_one", "password", "password");

        Assert.Equal("Password needs an uppercase letter, a number and a special symbol.", result.Error);
    }

    [Fact]
    public async Task CreateAccount_NamesOnlyTheMissingPart()
    {
        var (service, _) = Create();

        var result = await service.CreateAccountAsync("agent_one", "Secret1234", "Secret1234");

        Assert.Equal("Password needs a special symbol.", result.Error);
    }

    [Fact]
    public async Task CreateAccount_RejectsMismatchedConfirmation()
    {
        var (service, repository) = Create();

        var result = await service.CreateAccountAsync("agent_one", "Secret123!", "Secret124!");

        Assert.False(result.Succeeded);
        Assert.Equal("Passwords do not match.", result.Error);
        Assert.Empty(repository.Accounts);
    }

    [Fact]
    public async Task CreateAccount_RejectsDuplicateUserNames_IgnoringCase()
    {
        var (service, repository) = Create();
        await service.CreateAccountAsync("agent_one", "Secret123!", "Secret123!");

        var result = await service.CreateAccountAsync("AGENT_ONE", "Another123!", "Another123!");

        Assert.False(result.Succeeded);
        Assert.Equal("That user name is already taken.", result.Error);
        Assert.Single(repository.Accounts);
    }

    [Fact]
    public async Task Login_Succeeds_WithCorrectCredentials_IgnoringUserNameCase()
    {
        var (service, _) = Create();
        await service.CreateAccountAsync("agent_one", "Secret123!", "Secret123!");

        var result = await service.LoginAsync("AGENT_ONE", "Secret123!");

        Assert.True(result.Succeeded);
        Assert.Equal("agent_one", result.Account!.Username);
    }

    [Fact]
    public async Task Login_GivesTheSameError_ForAWrongPassword_AndAnUnknownUser()
    {
        var (service, _) = Create();
        await service.CreateAccountAsync("agent_one", "Secret123!", "Secret123!");

        var wrongPassword = await service.LoginAsync("agent_one", "WrongPassword1!");
        var unknownUser = await service.LoginAsync("nobody", "Secret123!");

        Assert.False(wrongPassword.Succeeded);
        Assert.False(unknownUser.Succeeded);
        Assert.Equal(wrongPassword.Error, unknownUser.Error);
    }

    [Fact]
    public async Task Login_FailsWhenFieldsAreEmpty()
    {
        var (service, _) = Create();

        var result = await service.LoginAsync("", "");

        Assert.False(result.Succeeded);
        Assert.Equal("Enter your user name and password.", result.Error);
    }
}
