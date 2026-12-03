using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Milemeter.Api.Common;
using Milemeter.Application.Km;

namespace Milemeter.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cars/{carId:guid}")]
public class FuelController(FuelService fuel) : ControllerBase
{
    [HttpGet("fuel-logs")]
    public async Task<IActionResult> ListFuelLogs(Guid carId, CancellationToken ct)
    {
        var logs = await fuel.ListAsync(CurrentUser.Id(User), carId, ct);
        return logs is null ? NotFound() : Ok(logs);
    }

    [HttpPost("fuel-logs")]
    public async Task<IActionResult> AddFuelLog(Guid carId, FuelLogRequest request, CancellationToken ct)
    {
        var result = await fuel.AddAsync(CurrentUser.Id(User), carId, request, ct);
        return result is FuelResult.Saved saved
            ? Created($"/api/cars/{carId}/fuel-logs/{saved.Log.Id}", saved.Log)
            : Map(carId, result);
    }

    [HttpPut("fuel-logs/{logId:guid}")]
    public async Task<IActionResult> UpdateFuelLog(Guid carId, Guid logId, FuelLogRequest request, CancellationToken ct) =>
        Map(carId, await fuel.UpdateAsync(CurrentUser.Id(User), carId, logId, request, ct));

    [HttpDelete("fuel-logs/{logId:guid}")]
    public async Task<IActionResult> DeleteFuelLog(Guid carId, Guid logId, CancellationToken ct) =>
        Map(carId, await fuel.DeleteAsync(CurrentUser.Id(User), carId, logId, ct));

    [HttpPost("odometer-resets")]
    public async Task<IActionResult> AddOdometerReset(Guid carId, ResetRequest request, CancellationToken ct) =>
        Map(carId, await fuel.AddResetAsync(CurrentUser.Id(User), carId, request, ct));

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(Guid carId, CancellationToken ct)
    {
        var stats = await fuel.StatsAsync(CurrentUser.Id(User), carId, ct);
        return stats is null ? NotFound() : Ok(stats);
    }

    private IActionResult Map(Guid carId, FuelResult result) => result switch
    {
        FuelResult.Saved saved => Ok(saved.Log),
        FuelResult.Deleted => NoContent(),
        FuelResult.NotFound => NotFound(),
        FuelResult.Invalid invalid => ValidationProblem(new ValidationProblemDetails(invalid.Errors)),
        FuelResult.OutOfOrder => ApiProblem.Create(400, "km_out_of_order",
            "The reading does not fit between the neighbouring fuel logs."),
        FuelResult.JumpUnconfirmed jump => ApiProblem.Create(409, "km_jump_unconfirmed",
            "The reading implies an unusually high distance per day. Confirm to save it anyway.",
            new Dictionary<string, object?>
            {
                ["previousReading"] = jump.PreviousReading,
                ["previousDate"] = jump.PreviousDate,
                ["reading"] = jump.Reading,
                ["days"] = jump.Days,
                ["kmPerDay"] = jump.KmPerDay,
            }),
        FuelResult.ResetSaved reset => Created($"/api/cars/{carId}/odometer-resets", reset.Reset),
        FuelResult.ResetBeforeExistingData => ApiProblem.Create(400, "reset_before_existing_data",
            "The reset date must be after the latest fuel log and service."),
        _ => throw new InvalidOperationException($"Unexpected fuel result {result.GetType().Name}."),
    };
}
