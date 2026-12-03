namespace Milemeter.Application.Auth;

public abstract record RegisterResult
{
    public sealed record Registered(Guid UserId, bool EmailSent) : RegisterResult;
    public sealed record EmailTaken : RegisterResult;
    public sealed record InvalidPassword(string Message) : RegisterResult;
}

public abstract record VerifyEmailResult
{
    public sealed record Verified(AuthResponse Auth) : VerifyEmailResult;
    public sealed record CodeRejected(OtpCheckResult Reason) : VerifyEmailResult;
}

public abstract record ResendResult
{
    public sealed record Accepted : ResendResult;
    public sealed record CoolingDown(int RetryAfterSeconds) : ResendResult;
    public sealed record SendFailed : ResendResult;
}

public abstract record LoginResult
{
    public sealed record LoggedIn(AuthResponse Auth) : LoginResult;
    public sealed record InvalidCredentials : LoginResult;
    public sealed record EmailNotVerified : LoginResult;
}

public abstract record ResetPasswordResult
{
    public sealed record Reset : ResetPasswordResult;
    public sealed record InvalidPassword(string Message) : ResetPasswordResult;
    public sealed record CodeRejected(OtpCheckResult Reason) : ResetPasswordResult;
}
