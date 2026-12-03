using Milemeter.Application.Km;
using Milemeter.Domain.Entities;

namespace Milemeter.Api.Tests.Unit;

public class ConsumptionTests
{
    [Fact]
    public void Between_two_full_tanks()
    {
        IReadOnlyList<FuelLog> logs =
        [
            MakeLog(new DateOnly(2026, 11, 1), 10000, 40m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 15), 10500, 30m, fullTank: true),
        ];

        var (last, average) = Consumption.Compute(logs);

        Assert.Equal<decimal?>(6.00m, last);
        Assert.Equal<decimal?>(6.00m, average);
    }

    [Fact]
    public void Partial_fills_add_liters()
    {
        IReadOnlyList<FuelLog> logs =
        [
            MakeLog(new DateOnly(2026, 11, 1), 10000, 40m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 8), 10250, 20m, fullTank: false),
            MakeLog(new DateOnly(2026, 11, 15), 10500, 25m, fullTank: true),
        ];

        var (last, average) = Consumption.Compute(logs);

        Assert.Equal<decimal?>(9.00m, last);
        Assert.Equal<decimal?>(9.00m, average);
    }

    [Fact]
    public void Missing_liters_skips_window()
    {
        IReadOnlyList<FuelLog> logs =
        [
            MakeLog(new DateOnly(2026, 11, 1), 10000, 40m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 8), 10250, null, fullTank: false),
            MakeLog(new DateOnly(2026, 11, 15), 10500, 25m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 22), 10800, 30m, fullTank: true),
        ];

        var (last, average) = Consumption.Compute(logs);

        Assert.Equal<decimal?>(10.00m, last);
        Assert.Equal<decimal?>(10.00m, average);
    }

    [Fact]
    public void Average_is_weighted()
    {
        IReadOnlyList<FuelLog> logs =
        [
            MakeLog(new DateOnly(2026, 11, 1), 10000, 40m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 15), 10500, 30m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 29), 10700, 20m, fullTank: true),
        ];

        var (last, average) = Consumption.Compute(logs);

        Assert.Equal<decimal?>(10.00m, last);
        Assert.Equal<decimal?>(7.14m, average);
    }

    [Fact]
    public void No_second_full_tank_is_null()
    {
        IReadOnlyList<FuelLog> logs =
        [
            MakeLog(new DateOnly(2026, 11, 1), 10000, 40m, fullTank: true),
            MakeLog(new DateOnly(2026, 11, 8), 10250, 20m, fullTank: false),
        ];

        var (last, average) = Consumption.Compute(logs);

        Assert.Null(last);
        Assert.Null(average);

        var (emptyLast, emptyAverage) = Consumption.Compute([]);
        Assert.Null(emptyLast);
        Assert.Null(emptyAverage);
    }

    private static FuelLog MakeLog(DateOnly date, int totalKm, decimal? liters, bool fullTank) => new()
    {
        CarId = Guid.NewGuid(),
        Date = date,
        TotalKm = totalKm,
        Liters = liters,
        FullTank = fullTank,
        CreatedAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
    };
}
