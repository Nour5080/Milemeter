using Milemeter.Domain.Enums;

namespace Milemeter.Domain.Entities;

public class OtpCode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid UserId { get; set; }
    public required OtpPurpose Purpose { get; set; }
    public required string CodeHash { get; set; }
    public required DateTimeOffset SentAtUtc { get; set; }
    public required DateTimeOffset ExpiresAtUtc { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
    public User User { get; set; } = null!;
}
