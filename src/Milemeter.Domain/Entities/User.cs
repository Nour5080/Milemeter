namespace Milemeter.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public bool EmailVerified { get; set; }
    public bool IsAdmin { get; set; }
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public required DateTimeOffset CreatedAtUtc { get; set; }
    public List<Car> Cars { get; set; } = [];
    public List<OtpCode> Otps { get; set; } = [];

    public void MarkEmailVerified()
    {
        EmailVerified = true;
    }

    public void SetNewPassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        EmailVerified = true;
        SecurityStamp = Guid.NewGuid().ToString("N");
    }
}
