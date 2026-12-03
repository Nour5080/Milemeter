using Milemeter.Application.Auth;
using Milemeter.Domain.Entities;

namespace Milemeter.Application.Abstractions;

public interface ITokenIssuer
{
    AuthResponse Issue(User user);
}
