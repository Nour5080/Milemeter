namespace Milemeter.Infrastructure.Security;

public class JwtOptions
{
    public string Issuer { get; set; } = "milemeter";
    public string Audience { get; set; } = "milemeter-app";
    public int LifetimeDays { get; set; } = 30;
    public string SigningKey { get; set; } = "";
}
