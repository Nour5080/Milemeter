using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Milemeter.Application.Abstractions;
using Milemeter.Application.Auth;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Security;

public class JwtTokenIssuer(IOptions<JwtOptions> options, TimeProvider time) : ITokenIssuer
{
    private readonly JwtOptions _options = options.Value;

    public AuthResponse Issue(User user)
    {
        var now = time.GetUtcNow();
        var expires = now.AddDays(_options.LifetimeDays);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = user.Id.ToString(),
                ["email"] = user.Email,
                ["stamp"] = user.SecurityStamp,
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        });

        return new AuthResponse(token, expires, user.Id, user.Email);
    }
}
