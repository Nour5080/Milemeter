using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Milemeter.Api.Common;
using Milemeter.Api.Contracts;
using Milemeter.Application.Auth;

namespace Milemeter.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request.Email, request.Password, ct);
        return result switch
        {
            RegisterResult.Registered registered =>
                StatusCode(StatusCodes.Status201Created, new RegisterResponse(registered.UserId, registered.EmailSent)),
            RegisterResult.EmailTaken => ApiProblem.Create(409, "email_taken", "Email is already registered."),
            RegisterResult.InvalidPassword invalid => InvalidPassword("password", invalid.Message),
            _ => throw new InvalidOperationException($"Unexpected register result {result.GetType().Name}."),
        };
    }

    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
    {
        var result = await auth.VerifyEmailAsync(request.Email, request.Code, ct);
        return result switch
        {
            VerifyEmailResult.Verified verified => Ok(verified.Auth),
            VerifyEmailResult.CodeRejected rejected => ApiProblem.ForOtp(rejected.Reason),
            _ => throw new InvalidOperationException($"Unexpected verify result {result.GetType().Name}."),
        };
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken ct)
    {
        // Always 202: the response never reveals whether the account exists.
        await auth.ForgotPasswordAsync(request.Email, ct);
        return Accepted();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await auth.ResetPasswordAsync(request.Email, request.Code, request.NewPassword, ct);
        return result switch
        {
            ResetPasswordResult.Reset => NoContent(),
            ResetPasswordResult.InvalidPassword invalid => InvalidPassword("newPassword", invalid.Message),
            ResetPasswordResult.CodeRejected rejected => ApiProblem.ForOtp(rejected.Reason),
            _ => throw new InvalidOperationException($"Unexpected reset result {result.GetType().Name}."),
        };
    }

    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(EmailRequest request, CancellationToken ct)
    {
        var result = await auth.ResendVerificationAsync(request.Email, ct);
        return result switch
        {
            ResendResult.Accepted => Accepted(),
            ResendResult.CoolingDown cooling => ApiProblem.Create(429, "otp_cooldown", "Please wait before requesting another code.",
                new Dictionary<string, object?> { ["retryAfterSeconds"] = cooling.RetryAfterSeconds }),
            ResendResult.SendFailed => ApiProblem.Create(503, "email_failed", "Could not send the email. Try again shortly."),
            _ => throw new InvalidOperationException($"Unexpected resend result {result.GetType().Name}."),
        };
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request.Email, request.Password, ct);
        return result switch
        {
            LoginResult.LoggedIn loggedIn => Ok(loggedIn.Auth),
            LoginResult.InvalidCredentials => ApiProblem.Create(401, "invalid_credentials", "Email or password is incorrect."),
            LoginResult.EmailNotVerified => ApiProblem.Create(403, "email_not_verified", "Verify your email before logging in."),
            _ => throw new InvalidOperationException($"Unexpected login result {result.GetType().Name}."),
        };
    }

    private IActionResult InvalidPassword(string key, string message)
    {
        ModelState.AddModelError(key, message);
        return ValidationProblem(ModelState);
    }
}
