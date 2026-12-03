using System.Text.RegularExpressions;
using Milemeter.Infrastructure.Email;

namespace Milemeter.Api.Tests.Infrastructure;

public class CapturingEmailSender : IEmailSender
{
    private readonly Lock _gate = new();
    private readonly List<EmailMessage> _sent = [];

    public List<EmailMessage> Sent
    {
        get
        {
            lock (_gate)
            {
                return [.. _sent];
            }
        }
    }

    public bool FailNext { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        lock (_gate)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new InvalidOperationException("Simulated SMTP failure");
            }

            _sent.Add(message);
        }

        return Task.CompletedTask;
    }

    public string LastCodeFor(string email)
    {
        EmailMessage? last;
        lock (_gate)
        {
            last = _sent.LastOrDefault(m => string.Equals(m.To, email, StringComparison.OrdinalIgnoreCase));
        }

        if (last is null)
            throw new InvalidOperationException($"No email was sent to {email}.");

        var match = Regex.Match(last.Text, @"\b\d{6}\b");
        if (!match.Success)
            throw new InvalidOperationException($"No 6-digit code found in the email to {email}.");

        return match.Value;
    }
}
