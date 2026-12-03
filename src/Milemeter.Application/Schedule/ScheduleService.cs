using Milemeter.Application.Abstractions;
using Milemeter.Application.Common;
using Milemeter.Application.Km;
using Milemeter.Domain.Entities;

namespace Milemeter.Application.Schedule;

public class ScheduleService(
    ICarRepository cars,
    ICarPartRepository carParts,
    IServiceRecordRepository serviceRecords,
    ICatalogRepository catalog,
    CarKmLoader loader,
    IUnitOfWork uow,
    TimeProvider time)
{
    private const int MinIntervalKm = 100;
    private const int MaxIntervalKm = 500_000;
    private const int MinIntervalMonths = 1;
    private const int MaxIntervalMonths = 240;

    public async Task<ScheduleDto?> GetAsync(Guid userId, Guid carId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return null;

        var carKm = await loader.LoadAsync(car, ct);
        var snapshot = await catalog.GetAsync(ct);
        var states = await carParts.ListForCarAsync(carId, ct);
        var total = carKm.State.KmForSchedule;
        var result = ScheduleCalculator.Compute(car, snapshot, states, total, carKm.Today);
        return new ScheduleDto(
            car.Id,
            carKm.ReadingNow(total),
            carKm.State.EstimatedKm is not null,
            result.HasSchedule,
            result.Items.Select(i => ToItemDto(i, carKm)).ToList());
    }

    public async Task<ScheduleCommandResult> SetLastChangeAsync(
        Guid userId, Guid carId, string partCode, LastChangeRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new ScheduleCommandResult.NotFound();

        if (!await PartExistsAsync(partCode, ct))
            return new ScheduleCommandResult.UnknownPart(partCode);

        var carKm = await loader.LoadAsync(car, ct);
        int? total = null;
        if (!request.Unknown)
        {
            var errors = new Dictionary<string, string[]>();
            if (request.Km is null && request.Date is null)
                errors["km"] = ["km or date is required"];
            else if (request.Km is int reading)
            {
                total = Odometer.ToTotal(reading, request.Date ?? carKm.Today, carKm.Resets);
                if (reading < 0 || total > carKm.State.CurrentTotalKm)
                    errors["km"] = [$"must be between 0 and {carKm.ReadingNow(carKm.State.CurrentTotalKm)}."];
            }
            if (request.Date is DateOnly date && date > Today())
                errors["date"] = ["must not be in the future."];

            if (errors.Count > 0)
                return new ScheduleCommandResult.Invalid(errors);
        }

        var state = await GetOrAddAsync(carId, partCode, ct);
        if (request.Unknown)
        {
            state.Unknown = true;
            state.LastChangedKm = null;
            state.LastChangedOn = null;
        }
        else
        {
            state.Unknown = false;
            state.LastChangedKm = total;
            state.LastChangedOn = request.Date;
        }

        await uow.SaveChangesAsync(ct);
        return new ScheduleCommandResult.Ok();
    }

    public async Task<ScheduleCommandResult> SetIntervalAsync(
        Guid userId, Guid carId, string partCode, IntervalRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new ScheduleCommandResult.NotFound();

        if (!await PartExistsAsync(partCode, ct))
            return new ScheduleCommandResult.UnknownPart(partCode);

        var errors = new Dictionary<string, string[]>();
        if (request.IntervalKm is null && request.IntervalMonths is null)
            errors["intervalKm"] = ["intervalKm or intervalMonths is required"];
        if (request.IntervalKm is int km && (km < MinIntervalKm || km > MaxIntervalKm))
            errors["intervalKm"] = [$"must be between {MinIntervalKm} and {MaxIntervalKm}."];
        if (request.IntervalMonths is int months && (months < MinIntervalMonths || months > MaxIntervalMonths))
            errors["intervalMonths"] = [$"must be between {MinIntervalMonths} and {MaxIntervalMonths}."];

        if (errors.Count > 0)
            return new ScheduleCommandResult.Invalid(errors);

        var state = await GetOrAddAsync(carId, partCode, ct);
        state.UserIntervalKm = request.IntervalKm;
        state.UserIntervalMonths = request.IntervalMonths;
        await uow.SaveChangesAsync(ct);
        return new ScheduleCommandResult.Ok();
    }

    public async Task<ScheduleCommandResult> ClearIntervalAsync(Guid userId, Guid carId, string partCode, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new ScheduleCommandResult.NotFound();

        if (!await PartExistsAsync(partCode, ct))
            return new ScheduleCommandResult.UnknownPart(partCode);

        var state = await GetOrAddAsync(carId, partCode, ct);
        state.UserIntervalKm = null;
        state.UserIntervalMonths = null;
        await uow.SaveChangesAsync(ct);
        return new ScheduleCommandResult.Ok();
    }

    public async Task<ScheduleCommandResult> RecordServiceAsync(
        Guid userId, Guid carId, ServiceRequest request, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return new ScheduleCommandResult.NotFound();

        var carKm = await loader.LoadAsync(car, ct);
        var parts = request.Parts ?? [];
        var errors = new Dictionary<string, string[]>();
        if (parts.Count == 0)
            errors["parts"] = ["at least one part is required"];
        else if (parts.Distinct().Count() != parts.Count)
            errors["parts"] = ["must not contain duplicates"];
        if (request.Date == default)
            errors["date"] = ["is required"];

        if (errors.Count > 0)
            return new ScheduleCommandResult.Invalid(errors);

        var snapshot = await catalog.GetAsync(ct);
        var known = snapshot.Parts.Select(p => p.Code).ToHashSet();
        foreach (var code in parts)
        {
            if (!known.Contains(code))
                return new ScheduleCommandResult.UnknownPart(code);
        }

        if (request.Date > Today())
            return new ScheduleCommandResult.Problem("service_date_in_future", "The service date cannot be in the future.");

        var total = Odometer.ToTotal(request.Km, request.Date, carKm.Resets);
        if (request.Km < 0 || total > carKm.State.CurrentTotalKm)
            return OutOfRange();

        foreach (var code in parts)
        {
            var state = await carParts.GetAsync(carId, code, ct);
            if (state?.LastChangedKm is int previous && total < previous)
                return OutOfRange();
        }

        var now = time.GetUtcNow();
        var records = new List<ServiceRecord>();
        foreach (var code in parts)
        {
            var state = await GetOrAddAsync(carId, code, ct);
            state.LastChangedKm = total;
            state.LastChangedOn = request.Date;
            state.Unknown = false;

            var record = new ServiceRecord
            {
                CarId = carId,
                PartCode = code,
                ChangedOn = request.Date,
                Km = total,
                CreatedAtUtc = now,
            };
            serviceRecords.Add(record);
            records.Add(record);
        }

        await uow.SaveChangesAsync(ct);
        return new ScheduleCommandResult.Recorded(records.Select(r => ToServiceDto(r, carKm)).ToList());
    }

    public async Task<List<ServiceRecordDto>?> ListServicesAsync(Guid userId, Guid carId, CancellationToken ct)
    {
        var car = await cars.GetForUserAsync(userId, carId, ct);
        if (car is null)
            return null;

        var carKm = await loader.LoadAsync(car, ct);
        var records = await serviceRecords.ListForCarAsync(carId, ct);
        return records.Select(r => ToServiceDto(r, carKm)).ToList();
    }

    public async Task<List<UnmatchedCarDto>> UnmatchedCarsAsync(CancellationToken ct)
    {
        var snapshot = await catalog.GetAsync(ct);
        var today = Today();
        var all = await cars.ListAllAsync(ct);

        var unmatched = new List<UnmatchedCarDto>();
        foreach (var car in all)
        {
            var schedule = ScheduleCalculator.Compute(car, snapshot, [], car.CurrentKm, today);
            var unconfirmed = schedule.Items.Where(i => i.Unconfirmed).Select(i => i.PartCode).ToList();
            if (schedule.HasSchedule && unconfirmed.Count == 0)
                continue;

            unmatched.Add(new UnmatchedCarDto(
                car.Id, car.Make, car.Model, car.Year, car.EngineSizeCc, car.FuelType,
                schedule.HasSchedule, unconfirmed));
        }

        return unmatched;
    }

    private DateOnly Today() => CairoClock.Today(time);

    private static ScheduleCommandResult.Problem OutOfRange() =>
        new("service_km_out_of_range", "The service km is outside the allowed range.");

    private async Task<bool> PartExistsAsync(string partCode, CancellationToken ct)
    {
        var snapshot = await catalog.GetAsync(ct);
        return snapshot.Parts.Any(p => p.Code == partCode);
    }

    private async Task<CarPart> GetOrAddAsync(Guid carId, string partCode, CancellationToken ct)
    {
        var state = await carParts.GetAsync(carId, partCode, ct);
        if (state is not null)
            return state;

        state = new CarPart { CarId = carId, PartCode = partCode };
        carParts.Add(state);
        return state;
    }

    private static ScheduleItemDto ToItemDto(ScheduleItem i, CarKm carKm) => new(
        i.PartCode, i.NameAr, i.NameEn, i.Safety,
        i.IntervalKm, i.IntervalMonths, i.RecommendedKm, i.RecommendedMonths, i.HasUserInterval,
        i.Source, i.Unconfirmed,
        i.LastChangedKm is int lastTotal ? (int?)carKm.ReadingAt(lastTotal, i.LastChangedOn ?? carKm.Today) : null,
        i.LastChangedOn, i.Unknown,
        i.Status.ToString(),
        i.NextDueKm is int nextTotal ? (int?)carKm.ReadingNow(nextTotal) : null,
        i.NextDueOn, i.RemainingKm, i.RemainingDays);

    private static ServiceRecordDto ToServiceDto(ServiceRecord r, CarKm carKm) =>
        new(r.Id, r.PartCode, r.ChangedOn, carKm.ReadingAt(r.Km, r.ChangedOn));
}
