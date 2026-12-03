using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Milemeter.Api.Common;
using Milemeter.Infrastructure.Persistence;
using Milemeter.Domain.Entities;

namespace Milemeter.Api.Account;

[ApiController]
[Route("api/me")]
[Authorize]
public class AccountController(AppDbContext db, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var id = CurrentUser.Id(User);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, ct);
        return user is null ? NotFound() : Ok(new { id = user.Id, email = user.Email });
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken ct)
    {
        var id = CurrentUser.Id(User);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return NotFound();

        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return ApiProblem.Create(400, "invalid_credentials", "Password is incorrect.");

        // Cars and OTP codes go with the user via ON DELETE CASCADE.
        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
