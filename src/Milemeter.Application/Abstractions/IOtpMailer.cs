using Milemeter.Domain.Enums;

namespace Milemeter.Application.Abstractions;

public interface IOtpMailer
{
    Task SendAsync(string toEmail, string code, OtpPurpose purpose, DateTimeOffset expiresAtUtc, CancellationToken ct);
}
