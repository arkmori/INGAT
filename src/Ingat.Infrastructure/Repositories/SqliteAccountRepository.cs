using Ingat.Application.Interfaces;
using Ingat.Domain.Entities;
using Ingat.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Ingat.Infrastructure.Repositories;

public sealed class SqliteAccountRepository : IAccountRepository
{
    private readonly IDbContextFactory<IngatDbContext> _contextFactory;

    public SqliteAccountRepository(IDbContextFactory<IngatDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<UserAccount?> FindByNormalizedUsernameAsync(
        string normalizedUsername,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await context.UserAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                account => account.NormalizedUsername == normalizedUsername,
                cancellationToken);
    }

    public async Task<bool> AddAsync(
        UserAccount account,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        context.UserAccounts.Add(account);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqliteException
            {
                SqliteExtendedErrorCode: 2067
            })
        {
            return false;
        }
    }

    public async Task<bool> CompleteLoginPhishingTutorialAsync(
        Guid accountId,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var account = await context.UserAccounts
            .SingleOrDefaultAsync(candidate => candidate.Id == accountId, cancellationToken);

        if (account is null) return false;

        account.CompleteLoginPhishingTutorial();
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
