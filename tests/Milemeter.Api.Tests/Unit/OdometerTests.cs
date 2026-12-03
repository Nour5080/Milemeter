using Milemeter.Application.Km;
using Milemeter.Domain.Entities;

namespace Milemeter.Api.Tests.Unit;

public class OdometerTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    [Fact]
    public void No_resets_reading_equals_total()
    {
        IReadOnlyList<OdometerReset> resets = [];

        Assert.Equal(12345, Odometer.ToTotal(12345, Today, resets));
        Assert.Equal(12345, Odometer.ToReading(12345, Today, resets));
    }

    [Fact]
    public void Reset_applies_from_its_date()
    {
        IReadOnlyList<OdometerReset> resets = [MakeReset(new DateOnly(2026, 6, 1), newReading: 0, offset: 100000)];

        Assert.Equal(500, Odometer.ToTotal(500, new DateOnly(2026, 5, 31), resets));
        Assert.Equal(100500, Odometer.ToTotal(500, new DateOnly(2026, 6, 1), resets));
        Assert.Equal(500, Odometer.ToReading(100500, new DateOnly(2026, 6, 1), resets));
        Assert.Equal(0, Odometer.Offset(resets, new DateOnly(2026, 5, 31)));
    }

    [Fact]
    public void Log_before_reset_ignores_it()
    {
        IReadOnlyList<OdometerReset> resets = [MakeReset(new DateOnly(2026, 6, 1), newReading: 0, offset: 100000)];

        Assert.Equal(50000, Odometer.ToReading(50000, new DateOnly(2026, 5, 31), resets));
    }

    [Fact]
    public void Two_resets_add_up()
    {
        IReadOnlyList<OdometerReset> resets =
        [
            MakeReset(new DateOnly(2026, 3, 1), newReading: 0, offset: 100000),
            MakeReset(new DateOnly(2026, 6, 1), newReading: 0, offset: 50000),
        ];

        Assert.Equal(100000, Odometer.Offset(resets, new DateOnly(2026, 4, 1)));
        Assert.Equal(150000, Odometer.Offset(resets, new DateOnly(2026, 7, 1)));
        Assert.Equal(150010, Odometer.ToTotal(10, new DateOnly(2026, 7, 1), resets));
        Assert.Equal(10, Odometer.ToReading(150010, new DateOnly(2026, 7, 1), resets));
    }

    private static OdometerReset MakeReset(DateOnly date, int newReading, int offset) => new()
    {
        CarId = Guid.NewGuid(),
        Date = date,
        NewReading = newReading,
        Offset = offset,
        CreatedAtUtc = DateTimeOffset.UtcNow,
    };
}
