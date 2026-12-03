using Milemeter.Domain.Entities;

namespace Milemeter.Application.Schedule;

public static class ModelMatcher
{
    private const int EngineToleranceCc = 50;

    // Returns the best candidate for the car: narrowest year range, then engine-specific rows, then first.
    public static T? Best<T>(
        IEnumerable<T> candidates,
        Car car,
        Func<T, (string Make, string Model, int YearFrom, int YearTo, int? EngineCc)> key)
    {
        return candidates
            .Select(c => (Candidate: c, Key: key(c)))
            .Where(x => Matches(x.Key, car))
            .OrderBy(x => x.Key.YearTo - x.Key.YearFrom)
            .ThenByDescending(x => x.Key.EngineCc.HasValue)
            .Select(x => (T?)x.Candidate)
            .FirstOrDefault();
    }

    private static bool Matches(
        (string Make, string Model, int YearFrom, int YearTo, int? EngineCc) row,
        Car car)
    {
        if (!string.Equals(row.Make.Trim(), car.Make.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        if (!string.Equals(row.Model.Trim(), car.Model.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        if (car.Year < row.YearFrom || car.Year > row.YearTo) return false;

        if (row.EngineCc is int cc)
        {
            if (car.EngineSizeCc is not int carCc) return false;
            if (Math.Abs(carCc - cc) > EngineToleranceCc) return false;
        }

        return true;
    }
}
