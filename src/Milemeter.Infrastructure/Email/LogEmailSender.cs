using Microsoft.Extensions.Logging;

namespace Milemeter.Infrastructure.Email;

public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        logger.LogWarning("OTP for {To}: {Subject}", message.To, message.Subject);
        return Task.CompletedTask;
    }
}
