namespace Ingat.Domain.Entities;

/// <summary>A player account for the INGAT workstation. Only a password hash is ever stored.</summary>
public sealed class UserAccount
{
    public UserAccount(Guid id, string username, string normalizedUsername, string passwordHash, DateTime createdAtUtc)
    {
        Id = id;
        Username = username;
        NormalizedUsername = normalizedUsername;
        PasswordHash = passwordHash;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    // Shown to the player, exactly as they typed it
    public string Username { get; private set; }

    // Upper-cased and trimmed, used for lookups and the unique check
    public string NormalizedUsername { get; private set; }

    // Single string holding the algorithm version, iterations, salt and hash
    public string PasswordHash { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public bool HasCompletedLoginPhishingTutorial { get; private set; }

    public void CompleteLoginPhishingTutorial() => HasCompletedLoginPhishingTutorial = true;
}
