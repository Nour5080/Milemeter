using System.ComponentModel.DataAnnotations;

namespace Milemeter.Api.Auth;

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password);

public sealed record VerifyEmailRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Code);

public sealed record EmailRequest(
    [Required, EmailAddress, MaxLength(256)] string Email);

public sealed record ResetPasswordRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Code,
    [Required] string NewPassword);

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Password);

public sealed record RegisterResponse(Guid UserId, bool EmailSent);

public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAtUtc, Guid UserId, string Email);
