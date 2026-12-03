using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Milemeter.Api.Common;
using Milemeter.Api.Contracts;
using Milemeter.Application.Accounts;

namespace Milemeter.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class AccountController(AccountService accounts) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var account = await accounts.GetAsync(CurrentUser.Id(User), ct);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken ct)
    {
        var result = await accounts.DeleteAsync(CurrentUser.Id(User), request.Password, ct);
        return result switch
        {
            DeleteAccountResult.Deleted => NoContent(),
            DeleteAccountResult.NotFound => NotFound(),
            DeleteAccountResult.InvalidPassword => ApiProblem.Create(400, "invalid_credentials", "Password is incorrect."),
            _ => throw new InvalidOperationException($"Unexpected delete result {result.GetType().Name}."),
        };
    }
}
