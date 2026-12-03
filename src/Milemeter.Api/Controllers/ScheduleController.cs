using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Milemeter.Api.Common;
using Milemeter.Application.Schedule;

namespace Milemeter.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cars/{carId:guid}")]
public class ScheduleController(ScheduleService schedule) : ControllerBase
{
    [HttpGet("schedule")]
    public async Task<IActionResult> GetSchedule(Guid carId, CancellationToken ct)
    {
        var result = await schedule.GetAsync(CurrentUser.Id(User), carId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("parts/{partCode}/last-change")]
    public async Task<IActionResult> SetLastChange(Guid carId, string partCode, LastChangeRequest request, CancellationToken ct) =>
        Map(await schedule.SetLastChangeAsync(CurrentUser.Id(User), carId, partCode, request, ct));

    [HttpPut("parts/{partCode}/interval")]
    public async Task<IActionResult> SetInterval(Guid carId, string partCode, IntervalRequest request, CancellationToken ct) =>
        Map(await schedule.SetIntervalAsync(CurrentUser.Id(User), carId, partCode, request, ct));

    [HttpDelete("parts/{partCode}/interval")]
    public async Task<IActionResult> ClearInterval(Guid carId, string partCode, CancellationToken ct) =>
        Map(await schedule.ClearIntervalAsync(CurrentUser.Id(User), carId, partCode, ct));

    [HttpPost("services")]
    public async Task<IActionResult> RecordService(Guid carId, ServiceRequest request, CancellationToken ct)
    {
        var result = await schedule.RecordServiceAsync(CurrentUser.Id(User), carId, request, ct);
        return result is ScheduleCommandResult.Recorded recorded
            ? Created($"/api/cars/{carId}/services", recorded.Records)
            : Map(result);
    }

    [HttpGet("services")]
    public async Task<IActionResult> ListServices(Guid carId, CancellationToken ct)
    {
        var records = await schedule.ListServicesAsync(CurrentUser.Id(User), carId, ct);
        return records is null ? NotFound() : Ok(records);
    }

    private IActionResult Map(ScheduleCommandResult result) => result switch
    {
        ScheduleCommandResult.Ok => NoContent(),
        ScheduleCommandResult.NotFound => NotFound(),
        ScheduleCommandResult.UnknownPart unknown => ApiProblem.Create(400, "unknown_part", $"Unknown part '{unknown.Code}'."),
        ScheduleCommandResult.Invalid invalid => ValidationProblem(new ValidationProblemDetails(invalid.Errors)),
        ScheduleCommandResult.Problem problem => ApiProblem.Create(400, problem.Code, problem.Title),
        _ => throw new InvalidOperationException($"Unexpected schedule result {result.GetType().Name}."),
    };
}
