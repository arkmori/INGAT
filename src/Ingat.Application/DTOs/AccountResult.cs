namespace Ingat.Application.DTOs;

public sealed record AccountResult(bool Succeeded, string? Error, AccountDto? Account)
{
    public static AccountResult Ok(AccountDto account) => new(true, null, account);
    public static AccountResult Fail(string error) => new(false, error, null);
}