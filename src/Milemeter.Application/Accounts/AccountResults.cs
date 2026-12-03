namespace Milemeter.Application.Accounts;

public sealed record AccountDto(Guid Id, string Email);

public abstract record DeleteAccountResult
{
    public sealed record Deleted : DeleteAccountResult;
    public sealed record NotFound : DeleteAccountResult;
    public sealed record InvalidPassword : DeleteAccountResult;
}
