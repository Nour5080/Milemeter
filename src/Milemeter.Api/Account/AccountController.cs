using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Milemeter.Api.Common;
using Milemeter.Api.Data;

namespace Milemeter.Api.Account;

[ApiController]
[Route("api/me")]
[Authorize]
public class AccountController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var id = CurrentUser.Id(User);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct);
        return user is null ? NotFound() : Ok(new { id = user.Id, email = user.Email });
    }
}
