using System.Security.Claims;

namespace Milemeter.Api.Common;

public static class CurrentUser
{
    public static Guid Id(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);
}
