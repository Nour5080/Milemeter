using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Milemeter.Api.Common;
using Milemeter.Infrastructure.Persistence;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Cars;

[ApiController]
[Route("api/cars")]
[Authorize]
public class CarsController(AppDbContext db, TimeProvider time) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var userId = CurrentUser.Id(User);
        var cars = await db.Cars.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.CreatedAtUtc)
            .ToListAsync(ct);
        return Ok(cars.Select(CarDto.From));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var car = await FindOwnedAsync(id, ct);
        return car is null ? NotFound() : Ok(CarDto.From(car));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CarRequest request, CancellationToken ct)
    {
        var errors = CarRequestValidator.Validate(request, time.GetUtcNow().Year);
        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errors));

        var now = time.GetUtcNow();
        var car = new Car
        {
            UserId = CurrentUser.Id(User),
            Make = request.Make!.Trim(),
            Model = request.Model!.Trim(),
            Year = request.Year,
            FuelType = request.FuelType,
            Transmission = request.Transmission,
            EngineSizeCc = request.EngineSizeCc,
            CurrentKm = request.CurrentKm,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        db.Cars.Add(car);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = car.Id }, CarDto.From(car));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, CarRequest request, CancellationToken ct)
    {
        var car = await FindOwnedAsync(id, ct);
        if (car is null)
            return NotFound();

        var errors = CarRequestValidator.Validate(request, time.GetUtcNow().Year);
        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errors));

        if (request.CurrentKm < car.CurrentKm)
            return ApiProblem.Create(400, "km_decreased", "Kilometers cannot go down.");

        car.Make = request.Make!.Trim();
        car.Model = request.Model!.Trim();
        car.Year = request.Year;
        car.FuelType = request.FuelType;
        car.Transmission = request.Transmission;
        car.EngineSizeCc = request.EngineSizeCc;
        car.CurrentKm = request.CurrentKm;
        car.UpdatedAtUtc = time.GetUtcNow();
        await db.SaveChangesAsync(ct);

        return Ok(CarDto.From(car));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var car = await FindOwnedAsync(id, ct);
        if (car is null)
            return NotFound();

        db.Cars.Remove(car);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // A car that is missing or belongs to another user is treated the same: not found.
    private Task<Car?> FindOwnedAsync(Guid id, CancellationToken ct)
    {
        var userId = CurrentUser.Id(User);
        return db.Cars.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);
    }
}
