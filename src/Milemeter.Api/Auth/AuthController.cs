using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Milemeter.Api.Common;
using Milemeter.Application.Auth;
using Milemeter.Infrastructure.Persistence;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Auth;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController(
    AppDbContext db,
    IPasswordHasher<User> hasher,
    OtpService otp,
    TokenService tokens,
    TimeProvider time) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = Emails.Normalize(request.Email);

        var passwordError = PasswordRules.Validate(request.Password);
        if (passwordError is not null)
        {
            ModelState.AddModelError("password", passwordError);
            return ValidationProblem(ModelState);
        }

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return EmailTaken();

        var user = new User { Email = email, PasswordHash = "", CreatedAtUtc = time.GetUtcNow() };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Unique index on Users.Email: a concurrent register won the race.
            return EmailTaken();
        }

        var sent = await otp.SendAsync(user, OtpPurpose.VerifyEmail, ct);
        return StatusCode(StatusCodes.Status201Created, new RegisterResponse(user.Id, sent is OtpSendResult.Sent));
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
    {
        var email = Emails.Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
            return ApiProblem.Create(400, "otp_invalid", "The code is incorrect.", new Dictionary<string, object?> { ["triesLeft"] = 0 });

        var result = await otp.CheckAsync(user, OtpPurpose.VerifyEmail, request.Code);
        if (OtpProblem(result) is { } problem)
            return problem;

        user.EmailVerified = true;
        await db.SaveChangesAsync(ct);
        return Ok(tokens.Issue(user));
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken ct)
    {
        var email = Emails.Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);

        // Always 202: the response never reveals whether the account exists.
        if (user is not null)
            await otp.SendAsync(user, OtpPurpose.ResetPassword, ct);

        return Accepted();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        // Validate before the code is checked, so a weak password does not burn the code.
        var passwordError = PasswordRules.Validate(request.NewPassword);
        if (passwordError is not null)
        {
            ModelState.AddModelError("newPassword", passwordError);
            return ValidationProblem(ModelState);
        }

        var email = Emails.Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
            return ApiProblem.Create(400, "otp_invalid", "The code is incorrect.", new Dictionary<string, object?> { ["triesLeft"] = 0 });

        var result = await otp.CheckAsync(user, OtpPurpose.ResetPassword, request.Code);
        if (OtpProblem(result) is { } problem)
            return problem;

        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.EmailVerified = true;
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(EmailRequest request, CancellationToken ct)
    {
        var email = Emails.Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);

        // Unknown or already verified: say nothing, send nothing.
        if (user is null || user.EmailVerified)
            return Accepted();

        switch (await otp.SendAsync(user, OtpPurpose.VerifyEmail, ct))
        {
            case OtpSendResult.Sent:
                return Accepted();
            case OtpSendResult.CoolingDown cooling:
                return ApiProblem.Create(429, "otp_cooldown", "Please wait before requesting another code.",
                    new Dictionary<string, object?> { ["retryAfterSeconds"] = cooling.RetryAfterSeconds });
            default:
                return ApiProblem.Create(503, "email_failed", "Could not send the email. Try again shortly.");
        }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var email = Emails.Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
            return InvalidCredentials();

        var verification = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return InvalidCredentials();

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(ct);
        }

        if (!user.EmailVerified)
            return ApiProblem.Create(403, "email_not_verified", "Verify your email before logging in.");

        return Ok(tokens.Issue(user));
    }

    private static IActionResult? OtpProblem(OtpCheckResult result) => result switch
    {
        OtpCheckResult.Valid => null,
        OtpCheckResult.Invalid invalid => ApiProblem.Create(400, "otp_invalid", "The code is incorrect.",
            new Dictionary<string, object?> { ["triesLeft"] = invalid.TriesLeft }),
        OtpCheckResult.Expired => ApiProblem.Create(400, "otp_expired", "The code has expired. Request a new one."),
        _ => ApiProblem.Create(400, "otp_locked", "Too many wrong attempts. Request a new code."),
    };

    private IActionResult EmailTaken() =>
        ApiProblem.Create(409, "email_taken", "Email is already registered.");

    private IActionResult InvalidCredentials() =>
        ApiProblem.Create(401, "invalid_credentials", "Email or password is incorrect.");
}
