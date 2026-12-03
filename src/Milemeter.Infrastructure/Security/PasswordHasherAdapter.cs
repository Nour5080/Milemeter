using Microsoft.AspNetCore.Identity;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Security;

public class PasswordHasherAdapter : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public PasswordCheck Verify(User user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) switch
        {
            PasswordVerificationResult.Failed => PasswordCheck.Failed,
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => throw new ArgumentOutOfRangeException(nameof(password)),
        };
}
