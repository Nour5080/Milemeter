using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Milemeter.Application.Abstractions;

namespace Milemeter.Api.Common;

public sealed class AdminRequirement : IAuthorizationRequirement
{
}

/// <summary>Succeeds only when the signed-in user is an admin. The flag is read from the database on each check.</summary>
public sealed class AdminRequirementHandler(IUserRepository users) : AuthorizationHandler<AdminRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var ct = context.Resource is HttpContext http ? http.RequestAborted : CancellationToken.None;
        var user = await users.GetByIdAsync(CurrentUser.Id(context.User), ct);
        if (user is { IsAdmin: true })
            context.Succeed(requirement);
    }
}
