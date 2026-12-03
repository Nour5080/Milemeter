using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Milemeter.Api.Common;
using Milemeter.Application.Cars;

namespace Milemeter.Api.Controllers;

[ApiController]
[Route("api/cars")]
[Authorize]
public class CarsController(CarService cars) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var list = await cars.ListAsync(CurrentUser.Id(User), ct);
        return Ok(list);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var car = await cars.GetAsync(CurrentUser.Id(User), id, ct);
        return car is null ? NotFound() : Ok(car);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CarRequest request, CancellationToken ct)
    {
        var result = await cars.CreateAsync(CurrentUser.Id(User), request, ct);
        return result switch
        {
            CarResult.Saved saved => CreatedAtAction(nameof(Get), new { id = saved.Car.Id }, saved.Car),
            CarResult.Invalid invalid => ValidationProblem(new ValidationProblemDetails(invalid.Errors)),
            _ => throw new InvalidOperationException($"Unexpected create result {result.GetType().Name}."),
        };
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, CarRequest request, CancellationToken ct)
    {
        var result = await cars.UpdateAsync(CurrentUser.Id(User), id, request, ct);
        return result switch
        {
            CarResult.Saved saved => Ok(saved.Car),
            CarResult.Invalid invalid => ValidationProblem(new ValidationProblemDetails(invalid.Errors)),
            CarResult.NotFound => NotFound(),
            CarResult.KmDecreased => ApiProblem.Create(400, "km_decreased", "Kilometers cannot go down."),
            _ => throw new InvalidOperationException($"Unexpected update result {result.GetType().Name}."),
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (!await cars.DeleteAsync(CurrentUser.Id(User), id, ct))
            return NotFound();

        return NoContent();
    }
}
