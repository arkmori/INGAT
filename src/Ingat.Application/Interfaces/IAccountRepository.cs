using Ingat.Domain.Entities;

namespace Ingat.Application.Interfaces;

public interface IAccountRepository
{
    Task<UserAccount?> FindByNormalizedUsernameAsync(string normalizedUsername,
        CancellationToken cancellationToken = default);

    // Returns false when the user name is already taken
    Task<bool> AddAsync(UserAccount account, CancellationToken cancellationToken = default);

    Task<bool> CompleteLoginPhishingTutorialAsync(Guid accountId, CancellationToken cancellationToken = default);
}
