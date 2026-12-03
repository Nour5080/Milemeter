using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Milemeter.Api.Common;
using Milemeter.Api.Data;
using Milemeter.Api.Data.Entities;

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

        switch (await otp.CheckAsync(user, OtpPurpose.VerifyEmail, request.Code))
        {
            case OtpCheckResult.Valid:
                user.EmailVerified = true;
                await db.SaveChangesAsync(ct);
                return Ok(tokens.Issue(user));
            case OtpCheckResult.Invalid invalid:
                return ApiProblem.Create(400, "otp_invalid", "The code is incorrect.",
                    new Dictionary<string, object?> { ["triesLeft"] = invalid.TriesLeft });
            case OtpCheckResult.Expired:
                return ApiProblem.Create(400, "otp_expired", "The code has expired. Request a new one.");
            default:
                return ApiProblem.Create(400, "otp_locked", "Too many wrong attempts. Request a new code.");
        }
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

    private IActionResult EmailTaken() =>
        ApiProblem.Create(409, "email_taken", "Email is already registered.");

    private IActionResult InvalidCredentials() =>
        ApiProblem.Create(401, "invalid_credentials", "Email or password is incorrect.");
}
