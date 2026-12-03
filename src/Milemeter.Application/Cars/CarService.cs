using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Application.Cars;

public class CarService(ICarRepository cars, IUnitOfWork uow, TimeProvider time)
{
    public async Task<List<CarDto>> ListAsync(Guid userId, CancellationToken ct)
    {
        var list = await cars.ListForUserAsync(userId, ct);
        return list.Select(CarDto.From).ToList();
    }

    public async Task<CarDto?> GetAsync(Guid userId, Guid carId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        return car is null ? null : CarDto.From(car);
    }

    public async Task<CarResult> CreateAsync(Guid userId, CarRequest request, CancellationToken ct)
    {
        var errors = CarRequestValidator.Validate(request, time.GetUtcNow().Year);
        if (errors.Count > 0)
            return new CarResult.Invalid(errors);

        var now = time.GetUtcNow();
        var car = new Car
        {
            UserId = userId,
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
        cars.Add(car);
        await uow.SaveChangesAsync(ct);

        return new CarResult.Saved(CarDto.From(car));
    }

    public async Task<CarResult> UpdateAsync(Guid userId, Guid carId, CarRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new CarResult.NotFound();

        var errors = CarRequestValidator.Validate(request, time.GetUtcNow().Year);
        if (errors.Count > 0)
            return new CarResult.Invalid(errors);

        if (!car.CanChangeKmTo(request.CurrentKm))
            return new CarResult.KmDecreased();

        car.Make = request.Make!.Trim();
        car.Model = request.Model!.Trim();
        car.Year = request.Year;
        car.FuelType = request.FuelType;
        car.Transmission = request.Transmission;
        car.EngineSizeCc = request.EngineSizeCc;
        car.CurrentKm = request.CurrentKm;
        car.UpdatedAtUtc = time.GetUtcNow();
        await uow.SaveChangesAsync(ct);

        return new CarResult.Saved(CarDto.From(car));
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid carId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return false;

        cars.Remove(car);
        await uow.SaveChangesAsync(ct);
        return true;
    }
}
