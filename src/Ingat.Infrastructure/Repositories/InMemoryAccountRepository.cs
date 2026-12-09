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
}