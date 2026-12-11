using Ingat.Application.Interfaces;
using Ingat.Domain.Entities;

namespace Ingat.Infrastructure.Repositories;

/// <summary>Temporary account store that lives only in memory. Replaced by a SQLite-backed repository later.</summary>
public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly object _lock = new();
    private readonly Dictionary<string, UserAccount> _accounts = new();

    public Task<UserAccount?> FindByNormalizedUsernameAsync(string normalizedUsername,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _accounts.TryGetValue(normalizedUsername, out var account);
            return Task.FromResult<UserAccount?>(account);
        }
    }

    public Task<bool> AddAsync(UserAccount account, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_accounts.TryAdd(account.NormalizedUsername, account));
        }
    }

    public Task<bool> CompleteLoginPhishingTutorialAsync(Guid accountId,
        CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var account = _accounts.Values.FirstOrDefault(candidate => candidate.Id == accountId);
            if (account is null) return Task.FromResult(false);

            account.CompleteLoginPhishingTutorial();
            return Task.FromResult(true);
        }
    }
}
