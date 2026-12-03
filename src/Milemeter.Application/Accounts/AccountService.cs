using Milemeter.Application.Abstractions;

namespace Milemeter.Application.Accounts;

public class AccountService(IUserRepository users, IUnitOfWork uow, IPasswordHasher hasher)
{
    public async Task<AccountDto?> GetAsync(Guid userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is null ? null : new AccountDto(user.Id, user.Email);
    }

    public async Task<DeleteAccountResult> DeleteAsync(Guid userId, string password, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        if (user is null)
            return new DeleteAccountResult.NotFound();

        if (hasher.Verify(user, password) == PasswordCheck.Failed)
            return new DeleteAccountResult.InvalidPassword();

        // Cars and OTP codes go with the user via ON DELETE CASCADE.
        users.Remove(user);
        await uow.SaveChangesAsync(ct);
        return new DeleteAccountResult.Deleted();
    }
}
