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

    // Returns an error message, or null when the password is strong enough
    public static string? ValidatePassword(string password)
    {
        if (password.Length < PasswordMinLength || password.Length > PasswordMaxLength)
            return $"Password must be {PasswordMinLength} to {PasswordMaxLength} characters.";

        var missing = new List<string>();
        if (!password.Any(char.IsAsciiLetterUpper)) missing.Add("an uppercase letter");
        if (!password.Any(char.IsAsciiDigit)) missing.Add("a number");
        if (!password.Any(IsSpecialSymbol)) missing.Add("a special symbol");

        return missing.Count == 0 ? null : $"Password needs {JoinWithAnd(missing)}.";
    }

    // Anything that is not a letter, a digit or whitespace counts as a symbol
    private static bool IsSpecialSymbol(char c) => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c);

    // "a", "a and b", "a, b and c"
    private static string JoinWithAnd(IReadOnlyList<string> items) => items.Count switch
    {
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}"
    };
}