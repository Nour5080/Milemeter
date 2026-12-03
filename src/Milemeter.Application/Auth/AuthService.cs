using Milemeter.Application.Abstractions;
using Milemeter.Application.Common;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Auth;

public class AuthService(
    IUserRepository users,
    IUnitOfWork uow,
    IPasswordHasher hasher,
    ITokenIssuer tokens,
    OtpService otp,
    TimeProvider time)
{
    public async Task<RegisterResult> RegisterAsync(string email, string password, CancellationToken ct)
    {
        var normalized = Emails.Normalize(email);

        var passwordError = PasswordRules.Validate(password);
        if (passwordError is not null)
            return new RegisterResult.InvalidPassword(passwordError);

        if (await users.EmailExistsAsync(normalized, ct))
            return new RegisterResult.EmailTaken();

        var user = new User { Email = normalized, PasswordHash = "", CreatedAtUtc = time.GetUtcNow() };
        user.PasswordHash = hasher.Hash(user, password);
        users.Add(user);

        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch (UniqueConstraintViolationException)
        {
            // Unique index on Users.Email: a concurrent register won the race.
            return new RegisterResult.EmailTaken();
        }

        var sent = await otp.SendAsync(user, OtpPurpose.VerifyEmail, ct);
        return new RegisterResult.Registered(user.Id, sent is OtpSendResult.Sent);
    }

    public async Task<VerifyEmailResult> VerifyEmailAsync(string email, string code, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(Emails.Normalize(email), ct);
        if (user is null)
            return new VerifyEmailResult.CodeRejected(new OtpCheckResult.Invalid(0));

        var result = await otp.CheckAsync(user, OtpPurpose.VerifyEmail, code);
        if (result is not OtpCheckResult.Valid)
            return new VerifyEmailResult.CodeRejected(result);

        user.MarkEmailVerified();
        await uow.SaveChangesAsync(ct);
        return new VerifyEmailResult.Verified(tokens.Issue(user));
    }

    public async Task<ResendResult> ResendVerificationAsync(string email, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(Emails.Normalize(email), ct);

        // Unknown or already verified: say nothing, send nothing.
        if (user is null || user.EmailVerified)
            return new ResendResult.Accepted();

        return await otp.SendAsync(user, OtpPurpose.VerifyEmail, ct) switch
        {
            OtpSendResult.Sent => new ResendResult.Accepted(),
            OtpSendResult.CoolingDown cooling => new ResendResult.CoolingDown(cooling.RetryAfterSeconds),
            _ => new ResendResult.SendFailed(),
        };
    }

    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(Emails.Normalize(email), ct);
        if (user is null)
            return new LoginResult.InvalidCredentials();

        var check = hasher.Verify(user, password);
        if (check == PasswordCheck.Failed)
            return new LoginResult.InvalidCredentials();

        if (check == PasswordCheck.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.Hash(user, password);
            await uow.SaveChangesAsync(ct);
        }

        if (!user.EmailVerified)
            return new LoginResult.EmailNotVerified();

        return new LoginResult.LoggedIn(tokens.Issue(user));
    }

    public async Task ForgotPasswordAsync(string email, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(Emails.Normalize(email), ct);

        // The caller always answers 202: the result never reveals whether the account exists.
        if (user is not null)
            await otp.SendAsync(user, OtpPurpose.ResetPassword, ct);
    }

    public async Task<ResetPasswordResult> ResetPasswordAsync(string email, string code, string newPassword, CancellationToken ct)
    {
        // Validate before the code is checked, so a weak password does not burn the code.
        var passwordError = PasswordRules.Validate(newPassword);
        if (passwordError is not null)
            return new ResetPasswordResult.InvalidPassword(passwordError);

        var user = await users.GetByEmailAsync(Emails.Normalize(email), ct);
        if (user is null)
            return new ResetPasswordResult.CodeRejected(new OtpCheckResult.Invalid(0));

        var result = await otp.CheckAsync(user, OtpPurpose.ResetPassword, code);
        if (result is not OtpCheckResult.Valid)
            return new ResetPasswordResult.CodeRejected(result);

        user.SetNewPassword(hasher.Hash(user, newPassword));
        await uow.SaveChangesAsync(ct);
        return new ResetPasswordResult.Reset();
    }
}
