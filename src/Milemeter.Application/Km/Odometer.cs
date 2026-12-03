using Milemeter.Domain.Entities;

namespace Milemeter.Application.Km;

public static class Odometer
{
    public static int Offset(IReadOnlyList<OdometerReset> resets, DateOnly date)
    {
        var sum = 0;
        foreach (var reset in resets)
        {
            if (reset.Date <= date)
                sum += reset.Offset;
        }

        return sum;
    }

    public static int ToTotal(int reading, DateOnly date, IReadOnlyList<OdometerReset> resets) =>
        reading + Offset(resets, date);

    public static int ToReading(int total, DateOnly date, IReadOnlyList<OdometerReset> resets) =>
        total - Offset(resets, date);
}
