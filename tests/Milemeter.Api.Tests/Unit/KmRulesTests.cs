using Milemeter.Application.Km;
using Milemeter.Domain.Entities;

namespace Milemeter.Api.Tests.Unit;

public class KmRulesTests
{
    [Fact]
    public void Between_neighbours_is_valid()
    {
        IReadOnlyList<FuelLog> others =
        [
            MakeLog(new DateOnly(2026, 1, 1), 10000),
            MakeLog(new DateOnly(2026, 3, 1), 20000),
        ];

        Assert.True(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 15000, carStoredKm: 20000));
    }

    [Fact]
    public void Below_previous_is_out_of_order()
    {
        IReadOnlyList<FuelLog> others =
        [
            MakeLog(new DateOnly(2026, 1, 1), 10000),
            MakeLog(new DateOnly(2026, 3, 1), 20000),
        ];

        Assert.False(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 9000, carStoredKm: 20000));
    }

    [Fact]
    public void Above_next_is_out_of_order()
    {
        IReadOnlyList<FuelLog> others =
        [
            MakeLog(new DateOnly(2026, 1, 1), 10000),
            MakeLog(new DateOnly(2026, 3, 1), 20000),
        ];

        Assert.False(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 21000, carStoredKm: 20000));
    }

    [Fact]
    public void Latest_below_car_km_is_out_of_order()
    {
        IReadOnlyList<FuelLog> others = [MakeLog(new DateOnly(2026, 1, 1), 10000)];

        Assert.False(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 15000, carStoredKm: 20000));
        Assert.True(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 20000, carStoredKm: 20000));
    }

    [Fact]
    public void Same_date_after_existing_is_previous()
    {
        IReadOnlyList<FuelLog> others =
        [
            MakeLog(new DateOnly(2026, 2, 1), 10000),
            MakeLog(new DateOnly(2026, 3, 1), 20000),
        ];

        Assert.False(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 9999, carStoredKm: 20000));
        Assert.True(KmRules.CheckOrder(others, new DateOnly(2026, 2, 1), 10500, carStoredKm: 20000));
    }

    [Fact]
    public void Jump_over_1000_per_day_is_flagged()
    {
        IReadOnlyList<FuelLog> others = [MakeLog(new DateOnly(2026, 11, 1), 10000)];

        var jump = KmRules.CheckJump(others, new DateOnly(2026, 12, 1), 40001, carStoredKm: 0, carStoredOn: new DateOnly(2026, 1, 1));

        Assert.NotNull(jump);
        Assert.Equal(10000, jump!.PreviousTotalKm);
        Assert.Equal(new DateOnly(2026, 11, 1), jump.PreviousDate);
        Assert.Equal(30, jump.Days);
        Assert.Equal(30001 / 30.0, jump.KmPerDay, 6);
    }

    [Fact]
    public void Exactly_1000_per_day_is_not_flagged()
    {
        IReadOnlyList<FuelLog> others = [MakeLog(new DateOnly(2026, 11, 1), 10000)];

        Assert.Null(KmRules.CheckJump(others, new DateOnly(2026, 12, 1), 40000, carStoredKm: 0, carStoredOn: new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void Same_day_counts_as_one_day()
    {
        IReadOnlyList<FuelLog> others = [MakeLog(new DateOnly(2026, 12, 3), 10000)];

        var jump = KmRules.CheckJump(others, new DateOnly(2026, 12, 3), 11001, carStoredKm: 0, carStoredOn: new DateOnly(2026, 1, 1));

        Assert.NotNull(jump);
        Assert.Equal(1, jump!.Days);
        Assert.Equal(1001.0, jump.KmPerDay, 6);
    }

    [Fact]
    public void First_log_uses_car_km_and_date()
    {
        IReadOnlyList<FuelLog> others = [];

        var jump = KmRules.CheckJump(others, new DateOnly(2026, 12, 1), 40001, carStoredKm: 10000, carStoredOn: new DateOnly(2026, 11, 1));

        Assert.NotNull(jump);
        Assert.Equal(10000, jump!.PreviousTotalKm);
        Assert.Equal(new DateOnly(2026, 11, 1), jump.PreviousDate);
        Assert.Equal(30, jump.Days);

        Assert.Null(KmRules.CheckJump(others, new DateOnly(2026, 12, 1), 40001, carStoredKm: 10000, carStoredOn: new DateOnly(2026, 12, 5)));
    }

    private static FuelLog MakeLog(DateOnly date, int totalKm, decimal? liters = null, bool fullTank = false) => new()
    {
        CarId = Guid.NewGuid(),
        Date = date,
        TotalKm = totalKm,
        Liters = liters,
        FullTank = fullTank,
        CreatedAtUtc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
    };
}
