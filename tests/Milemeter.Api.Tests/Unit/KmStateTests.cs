using Milemeter.Application.Km;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Tests.Unit;

public class KmStateTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    [Fact]
    public void Current_is_max_of_car_logs_services()
    {
        Assert.Equal(20000, KmState.Compute(MakeCar(20000), [], [], Today).CurrentTotalKm);
        Assert.Equal(25000, KmState.Compute(MakeCar(20000), [MakeLog(new DateOnly(2026, 11, 1), 25000)], [], Today).CurrentTotalKm);
        Assert.Equal(30000, KmState.Compute(MakeCar(20000), [], [MakeService(new DateOnly(2026, 11, 1), 30000)], Today).CurrentTotalKm);
    }

    [Fact]
    public void Estimate_needs_two_logs_over_14_days()
    {
        var single = KmState.Compute(MakeCar(0), [MakeLog(new DateOnly(2026, 11, 1), 10000)], [], Today);
        Assert.Null(single.EstimatedKm);
        Assert.Null(single.KmPerDay);

        var thirteenDays = KmState.Compute(
            MakeCar(0),
            [MakeLog(new DateOnly(2026, 11, 1), 10000), MakeLog(new DateOnly(2026, 11, 14), 10130)],
            [],
            Today);
        Assert.Null(thirteenDays.EstimatedKm);
        Assert.Null(thirteenDays.KmPerDay);

        var fourteenDays = KmState.Compute(
            MakeCar(0),
            [MakeLog(new DateOnly(2026, 11, 1), 10000), MakeLog(new DateOnly(2026, 11, 15), 10140)],
            [],
            Today);
        Assert.Equal(10.0, fourteenDays.KmPerDay);
    }

    [Fact]
    public void Estimate_ignores_logs_older_than_90_days()
    {
        var logs = new[]
        {
            MakeLog(new DateOnly(2026, 8, 1), 1000),
            MakeLog(new DateOnly(2026, 11, 1), 10000),
            MakeLog(new DateOnly(2026, 11, 15), 10140),
        };

        var result = KmState.Compute(MakeCar(0), logs, [], Today);

        Assert.Equal(10.0, result.KmPerDay);
        Assert.Equal(10320, result.EstimatedKm);
    }

    [Fact]
    public void Estimate_projects_to_today()
    {
        var logs = new[]
        {
            MakeLog(new DateOnly(2026, 11, 1), 10000),
            MakeLog(new DateOnly(2026, 11, 21), 10301),
        };

        var result = KmState.Compute(MakeCar(0), logs, [], Today);

        Assert.Equal(15.05, result.KmPerDay!.Value, 6);
        Assert.Equal(10481, result.EstimatedKm);
        Assert.Equal(10481, result.KmForSchedule);
    }

    [Fact]
    public void Estimate_not_returned_when_not_above_current()
    {
        var logs = new[]
        {
            MakeLog(new DateOnly(2026, 11, 1), 10000),
            MakeLog(new DateOnly(2026, 11, 21), 10301),
        };

        var result = KmState.Compute(MakeCar(20000), logs, [], Today);

        Assert.Null(result.EstimatedKm);
        Assert.Equal(15.05, result.KmPerDay!.Value, 6);
        Assert.Equal(20000, result.KmForSchedule);
    }

    private static Car MakeCar(int currentKm) => new()
    {
        UserId = Guid.NewGuid(),
        Make = "Toyota",
        Model = "Corolla",
        Year = 2020,
        FuelType = FuelType.Petrol,
        Transmission = Transmission.Manual,
        CurrentKm = currentKm,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow,
    };

    private static FuelLog MakeLog(DateOnly date, int totalKm) => new()
    {
        CarId = Guid.NewGuid(),
        Date = date,
        TotalKm = totalKm,
        FullTank = true,
        CreatedAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
    };

    private static ServiceRecord MakeService(DateOnly date, int km) => new()
    {
        CarId = Guid.NewGuid(),
        PartCode = "OIL",
        ChangedOn = date,
        Km = km,
        CreatedAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
    };
}
