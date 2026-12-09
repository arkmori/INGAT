namespace Ingat.Application.Validation;

/// <summary>Hides sensitive partner contact details until the player deliberately reveals them.</summary>
public static class Masking
{
    private const char Dot = '•';

    // "Maria Santos" -> "M••• S•••"
    public static string Person(string value) =>
        string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word[0] + new string(Dot, 3)));

    // "+63 917 555 4821" -> "+63 9•• ••• 4821"
    public static string Number(string value)
    {
        var chars = value.ToCharArray();
        for (int i = 5; i < chars.Length - 4; i++)
            if (char.IsDigit(chars[i])) chars[i] = Dot;
        return new string(chars);
    }

    // "maria.santos@example.test" -> "m•••@example.test"
    public static string Email(string value)
    {
        int at = value.IndexOf('@');
        return at <= 0 ? new string(Dot, 4) : value[0] + new string(Dot, 3) + value[at..];
    }
}
