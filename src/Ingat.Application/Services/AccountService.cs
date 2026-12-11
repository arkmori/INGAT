using Ingat.Application.DTOs;
using Ingat.Application.Interfaces;
using Ingat.Application.Validation;
using Ingat.Domain.Entities;

namespace Ingat.Application.Services;

/// <summary>Creates accounts and checks logins. Knows nothing about how accounts are stored.</summary>
public sealed class AccountService
{
    // Same message for an unknown user and a wrong password, so neither is revealed
    private const string LoginFailed = "Incorrect user name or password.";

    private readonly IAccountRepository _accounts;
    private readonly IPasswordHasher _hasher;

    public AccountService(IAccountRepository accounts, IPasswordHasher hasher)
    {
        _accounts = accounts;
        _hasher = hasher;
    }

    public async Task<AccountResult> CreateAccountAsync(string? username, string? password, string? confirmPassword,
        CancellationToken cancellationToken = default)
    {
        username ??= string.Empty;
        password ??= string.Empty;

        var error = AccountRules.ValidateUsername(username) ?? AccountRules.ValidatePassword(password);
        if (error is not null) return AccountResult.Fail(error);

        if (password != confirmPassword) return AccountResult.Fail("Passwords do not match.");

        var trimmed = username.Trim();
        var account = new UserAccount(
            Guid.NewGuid(),
            trimmed,
            AccountRules.NormalizeUsername(trimmed),
            _hasher.Hash(password),
            DateTime.UtcNow);

        var added = await _accounts.AddAsync(account, cancellationToken);
        return added
            ? AccountResult.Ok(ToDto(account))
            : AccountResult.Fail("That user name is already taken.");
    }

    public async Task<AccountResult> LoginAsync(string? username, string? password,
        CancellationToken cancellationToken = default)
    {
        username ??= string.Empty;
        password ??= string.Empty;

        if (username.Trim().Length == 0 || password.Length == 0)
            return AccountResult.Fail("Enter your user name and password.");

        var account = await _accounts.FindByNormalizedUsernameAsync(
            AccountRules.NormalizeUsername(username), cancellationToken);

        if (account is null || !_hasher.Verify(password, account.PasswordHash))
            return AccountResult.Fail(LoginFailed);

        return AccountResult.Ok(ToDto(account));
    }

    public Task<bool> CompleteLoginPhishingTutorialAsync(Guid accountId,
        CancellationToken cancellationToken = default) =>
        _accounts.CompleteLoginPhishingTutorialAsync(accountId, cancellationToken);

    private static AccountDto ToDto(UserAccount account) =>
        new(account.Id, account.Username, account.HasCompletedLoginPhishingTutorial);
}
