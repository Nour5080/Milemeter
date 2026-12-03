using Milemeter.Domain.Entities;

namespace Milemeter.Application.Km;

public sealed record JumpCheck(int PreviousTotalKm, DateOnly PreviousDate, int Days, double KmPerDay);

public static class KmRules
{
    private const double MaxKmPerDay = 1000;

    public static bool CheckOrder(IReadOnlyList<FuelLog> others, DateOnly date, int totalKm, int carStoredKm)
    {
        var (previous, next) = Neighbours(others, date);

        if (previous is not null && totalKm < previous.TotalKm)
            return false;
        if (next is not null && totalKm > next.TotalKm)
            return false;

        return next is not null || totalKm >= carStoredKm;
    }

    public static JumpCheck? CheckJump(
        IReadOnlyList<FuelLog> others,
        DateOnly date,
        int totalKm,
        int carStoredKm,
        DateOnly carStoredOn)
    {
        var (previous, _) = Neighbours(others, date);

        int referenceKm;
        DateOnly referenceDate;
        if (previous is not null)
        {
            referenceKm = previous.TotalKm;
            referenceDate = previous.Date;
        }
        else if (carStoredOn <= date)
        {
            referenceKm = carStoredKm;
            referenceDate = carStoredOn;
        }
        else
        {
            return null;
        }

        var days = Math.Max(1, date.DayNumber - referenceDate.DayNumber);
        var kmPerDay = (totalKm - referenceKm) / (double)days;

        return kmPerDay > MaxKmPerDay
            ? new JumpCheck(referenceKm, referenceDate, days, kmPerDay)
            : null;
    }

    internal static (FuelLog? Previous, FuelLog? Next) Neighbours(IReadOnlyList<FuelLog> others, DateOnly date)
    {
        var sorted = others.OrderBy(l => l.Date).ThenBy(l => l.CreatedAtUtc).ToList();
        var previous = sorted.LastOrDefault(l => l.Date <= date);
        var next = sorted.FirstOrDefault(l => l.Date > date);
        return (previous, next);
    }
}
