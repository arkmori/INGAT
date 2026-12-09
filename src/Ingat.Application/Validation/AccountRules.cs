namespace Ingat.Application.Validation;

public static class AccountRules
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 20;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 64;

    public static string NormalizeUsername(string username) => username.Trim().ToUpperInvariant();

    // Returns an error message, or null when the user name is fine
    public static string? ValidateUsername(string username)
    {
        var trimmed = username.Trim();

        if (trimmed.Length < UsernameMinLength || trimmed.Length > UsernameMaxLength)
            return $"User name must be {UsernameMinLength} to {UsernameMaxLength} characters.";

        if (!trimmed.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            return "User name can only use letters, numbers and underscores.";

        return null;
    }

    // Returns an error message, or null when the password is fine
    public static string? ValidatePassword(string password)
    {
        if (password.Length < PasswordMinLength || password.Length > PasswordMaxLength)
            return $"Password must be {PasswordMinLength} to {PasswordMaxLength} characters.";

        return null;
    }
}