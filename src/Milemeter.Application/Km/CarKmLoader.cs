using Milemeter.Application.Abstractions;
using Milemeter.Application.Common;
using Milemeter.Domain.Entities;

namespace Milemeter.Application.Km;

public sealed record CarKm(
    List<FuelLog> Logs,
    List<ServiceRecord> Services,
    List<OdometerReset> Resets,
    KmState State,
    DateOnly Today)
{
    public int ReadingNow(int total) => Odometer.ToReading(total, Today, Resets);

    public int ReadingAt(int total, DateOnly date) => Odometer.ToReading(total, date, Resets);
}

public class CarKmLoader(
    IFuelLogRepository fuelLogs,
    IServiceRecordRepository serviceRecords,
    IOdometerResetRepository odometerResets,
    TimeProvider time)
{
    public async Task<CarKm> LoadAsync(Car car, CancellationToken ct)
    {
        var logs = await fuelLogs.ListForCarAsync(car.Id, ct);
        var services = await serviceRecords.ListForCarAsync(car.Id, ct);
        var resets = await odometerResets.ListForCarAsync(car.Id, ct);
        var today = CairoClock.Today(time);
        var state = KmState.Compute(car, logs, services, today);
        return new CarKm(logs, services, resets, state, today);
    }
}
