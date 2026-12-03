using Milemeter.Application.Abstractions;
using Milemeter.Domain.Enums;

namespace Milemeter.Infrastructure.Email;

public class OtpMailer(IEmailSender sender) : IOtpMailer
{
    public Task SendAsync(string toEmail, string code, OtpPurpose purpose, DateTimeOffset expiresAtUtc, CancellationToken ct) =>
        sender.SendAsync(OtpEmail.Build(toEmail, code, purpose, expiresAtUtc), ct);
}
