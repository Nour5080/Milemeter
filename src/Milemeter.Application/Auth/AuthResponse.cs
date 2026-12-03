namespace Milemeter.Application.Auth;

public sealed record AuthResponse(string Token, DateTimeOffset ExpiresAtUtc, Guid UserId, string Email);
