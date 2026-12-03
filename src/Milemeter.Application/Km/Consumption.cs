using Milemeter.Domain.Entities;

namespace Milemeter.Application.Km;

public static class Consumption
{
    public static (decimal? Last, decimal? Average) Compute(IReadOnlyList<FuelLog> logs)
    {
        var sorted = logs.OrderBy(l => l.Date).ThenBy(l => l.CreatedAtUtc).ToList();

        decimal? last = null;
        decimal totalLiters = 0;
        decimal totalKm = 0;
        var previousFull = -1;

        for (var i = 0; i < sorted.Count; i++)
        {
            if (!sorted[i].FullTank)
                continue;

            if (previousFull >= 0)
            {
                var window = sorted.GetRange(previousFull + 1, i - previousFull);
                decimal km = sorted[i].TotalKm - sorted[previousFull].TotalKm;

                if (km > 0 && window.All(l => l.Liters is not null))
                {
                    var liters = window.Sum(l => l.Liters!.Value);
                    totalLiters += liters;
                    totalKm += km;
                    last = Round(liters / km * 100);
                }
            }

            previousFull = i;
        }

        decimal? average = totalKm > 0 ? Round(totalLiters / totalKm * 100) : null;

        return (last, average);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
