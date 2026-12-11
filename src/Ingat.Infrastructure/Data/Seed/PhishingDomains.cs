namespace Ingat.Infrastructure.Data.Seed;

// Fictional lookalikes of ingatmail.com; ".example" never resolves
public static class PhishingDomains
{
    public static IReadOnlyList<string> All { get; } = new[]
    {
        "ingatrnail", "1ngatmail", "ingatmai1", "ingatmall", "ingatmial", "ignatmail", "ingaatmail", "ingatmaill",
        "inqatmail", "lngatmail", "ingat-mail", "ingatmail-secure", "ingatmail-login", "ingatmail-support",
        "ingatmail-hr", "ingatmail-verify", "secure-ingatmail", "ingatmail-it", "ingatmail-payroll", "myingatmail",
        "ingatmail-portal", "ingatmail-account", "ingatmails", "ingatmail-mfa",
    }.Select(d => d + ".example").ToArray();
}
