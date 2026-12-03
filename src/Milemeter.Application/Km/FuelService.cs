using Milemeter.Application.Abstractions;
using Milemeter.Application.Common;
using Milemeter.Domain.Entities;

namespace Milemeter.Application.Km;

public class FuelService(
    ICarRepository cars,
    IFuelLogRepository fuelLogs,
    IOdometerResetRepository odometerResets,
    CarKmLoader loader,
    IUnitOfWork uow,
    TimeProvider time)
{
    private const decimal MaxLiters = 200m;

    public async Task<FuelResult> AddAsync(Guid userId, Guid carId, FuelLogRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new FuelResult.NotFound();

        var km = await loader.LoadAsync(car, ct);
        var errors = ValidateLog(request, km.Today);
        if (errors.Count > 0)
            return new FuelResult.Invalid(errors);

        var total = Odometer.ToTotal(request.Reading, request.Date, km.Resets);
        var blocked = CheckOrderAndJump(car, km, km.Logs, request, total);
        if (blocked is not null)
            return blocked;

        var log = new FuelLog
        {
            CarId = carId,
            Date = request.Date,
            TotalKm = total,
            Liters = request.Liters,
            FullTank = request.FullTank,
            CreatedAtUtc = time.GetUtcNow(),
        };
        fuelLogs.Add(log);
        await uow.SaveChangesAsync(ct);

        return new FuelResult.Saved(ToDto(log, km));
    }

    public async Task<FuelResult> UpdateAsync(Guid userId, Guid carId, Guid logId, FuelLogRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new FuelResult.NotFound();

        var log = await fuelLogs.GetAsync(carId, logId, ct);
        if (log is null)
            return new FuelResult.NotFound();

        var km = await loader.LoadAsync(car, ct);
        var errors = ValidateLog(request, km.Today);
        if (errors.Count > 0)
            return new FuelResult.Invalid(errors);

        var total = Odometer.ToTotal(request.Reading, request.Date, km.Resets);
        var others = km.Logs.Where(l => l.Id != logId).ToList();
        var blocked = CheckOrderAndJump(car, km, others, request, total);
        if (blocked is not null)
            return blocked;

        log.Date = request.Date;
        log.TotalKm = total;
        log.Liters = request.Liters;
        log.FullTank = request.FullTank;
        await uow.SaveChangesAsync(ct);

        return new FuelResult.Saved(ToDto(log, km));
    }

    public async Task<FuelResult> DeleteAsync(Guid userId, Guid carId, Guid logId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new FuelResult.NotFound();

        var log = await fuelLogs.GetAsync(carId, logId, ct);
        if (log is null)
            return new FuelResult.NotFound();

        fuelLogs.Remove(log);
        await uow.SaveChangesAsync(ct);
        return new FuelResult.Deleted();
    }

    public async Task<List<FuelLogDto>?> ListAsync(Guid userId, Guid carId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return null;

        var km = await loader.LoadAsync(car, ct);
        return km.Logs
            .OrderByDescending(l => l.Date)
            .ThenByDescending(l => l.CreatedAtUtc)
            .Select(l => ToDto(l, km))
            .ToList();
    }

    public async Task<FuelResult> AddResetAsync(Guid userId, Guid carId, ResetRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new FuelResult.NotFound();

        var km = await loader.LoadAsync(car, ct);
        var currentReading = km.ReadingNow(km.State.CurrentTotalKm);

        var errors = new Dictionary<string, string[]>();
        if (request.Date == default)
            errors["date"] = ["is required"];
        else if (request.Date > km.Today)
            errors["date"] = ["must not be in the future."];

        if (request.NewReading < 0)
            errors["newReading"] = ["must be 0 or more."];
        else if (request.NewReading == currentReading)
            errors["newReading"] = ["must differ from the current reading."];

        if (errors.Count > 0)
            return new FuelResult.Invalid(errors);

        var existingDates = km.Logs.Select(l => l.Date)
            .Concat(km.Services.Select(s => s.ChangedOn))
            .ToList();
        if (existingDates.Count > 0 && request.Date <= existingDates.Max())
            return new FuelResult.ResetBeforeExistingData();

        // Stored as a delta: the reading becomes NewReading from today onwards, on top of earlier resets.
        var reset = new OdometerReset
        {
            CarId = carId,
            Date = request.Date,
            NewReading = request.NewReading,
            Offset = currentReading - request.NewReading,
            CreatedAtUtc = time.GetUtcNow(),
        };
        odometerResets.Add(reset);
        await uow.SaveChangesAsync(ct);

        return new FuelResult.ResetSaved(new OdometerResetDto(reset.Id, reset.Date, reset.NewReading, reset.Offset));
    }

    public async Task<CarStatsDto?> StatsAsync(Guid userId, Guid carId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return null;

        var km = await loader.LoadAsync(car, ct);
        var (lastConsumption, averageConsumption) = Consumption.Compute(km.Logs);
        var state = km.State;

        return new CarStatsDto(
            Reading: km.ReadingNow(state.CurrentTotalKm),
            TotalKm: state.CurrentTotalKm,
            EstimatedKm: state.EstimatedKm,
            EstimatedReading: state.EstimatedKm is int estimate ? (int?)km.ReadingNow(estimate) : null,
            KmPerDay: state.KmPerDay is double perDay ? (double?)Math.Round(perDay, 1) : null,
            LastConsumption: lastConsumption,
            AvgConsumption: averageConsumption);
    }

    private static Dictionary<string, string[]> ValidateLog(FuelLogRequest request, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Date == default)
            errors["date"] = ["is required"];
        else if (request.Date > today)
            errors["date"] = ["must not be in the future."];

        if (request.Reading < 0)
            errors["reading"] = ["must be 0 or more."];

        if (request.Liters is decimal liters && (liters <= 0 || liters > MaxLiters))
            errors["liters"] = ["must be greater than 0 and at most 200."];

        return errors;
    }

    private static FuelResult? CheckOrderAndJump(
        Car car, CarKm km, IReadOnlyList<FuelLog> others, FuelLogRequest request, int total)
    {
        if (!KmRules.CheckOrder(others, request.Date, total, car.CurrentKm))
            return new FuelResult.OutOfOrder();

        if (request.ConfirmJump)
            return null;

        var jump = KmRules.CheckJump(others, request.Date, total, car.CurrentKm, CairoClock.DateOf(car.UpdatedAtUtc));
        if (jump is null)
            return null;

        return new FuelResult.JumpUnconfirmed(
            km.ReadingAt(jump.PreviousTotalKm, jump.PreviousDate),
            jump.PreviousDate,
            request.Reading,
            jump.Days,
            Math.Round(jump.KmPerDay, 1));
    }

    private static FuelLogDto ToDto(FuelLog log, CarKm km) =>
        new(log.Id, log.Date, km.ReadingAt(log.TotalKm, log.Date), log.Liters, log.FullTank);
}
