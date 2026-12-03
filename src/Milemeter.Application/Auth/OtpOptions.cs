namespace Milemeter.Application.Auth;

public class OtpOptions
{
    public int CodeLifetimeMinutes { get; set; } = 10;
    public int ResendCooldownSeconds { get; set; } = 60;
    public int MaxAttempts { get; set; } = 5;
    public string HashKey { get; set; } = "";
}
