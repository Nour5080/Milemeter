using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Milemeter.Api.Common;
using Milemeter.Application.Catalog;
using Milemeter.Application.Schedule;

namespace Milemeter.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "Admin")]
public class AdminController(CatalogService catalog, ScheduleService schedule) : ControllerBase
{
    [HttpGet("unmatched-cars")]
    public async Task<IActionResult> GetUnmatchedCars(CancellationToken ct)
    {
        return Ok(await schedule.UnmatchedCarsAsync(ct));
    }

    [HttpGet("catalog")]
    public async Task<IActionResult> GetCatalog(CancellationToken ct)
    {
        return Ok(await catalog.GetAsync(ct));
    }

    [HttpPut("catalog")]
    public async Task<IActionResult> PutCatalog([FromBody] CatalogDocument? document, CancellationToken ct)
    {
        if (document is null)
            return ApiProblem.Create(400, "catalog_invalid", "The catalog has errors.",
                new Dictionary<string, object?> { ["errors"] = new[] { "body: required" } });

        var errors = await catalog.ReplaceAsync(document, ct);
        if (errors.Count == 0)
            return NoContent();

        return ApiProblem.Create(400, "catalog_invalid", "The catalog has errors.",
            new Dictionary<string, object?> { ["errors"] = errors });
    }
}
