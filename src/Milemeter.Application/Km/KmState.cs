using Milemeter.Domain.Entities;

namespace Milemeter.Application.Km;

public sealed record KmState(int CurrentTotalKm, int? EstimatedKm, double? KmPerDay)
{
    private const int WindowDays = 90;
    private const int MinSpanDays = 14;

    public int KmForSchedule => EstimatedKm ?? CurrentTotalKm;

    public static KmState Compute(
        Car car,
        IReadOnlyList<FuelLog> logs,
        IReadOnlyList<ServiceRecord> services,
        DateOnly today)
    {
        var current = car.CurrentKm;
        foreach (var log in logs)
            current = Math.Max(current, log.TotalKm);
        foreach (var service in services)
            current = Math.Max(current, service.Km);

        var cutoff = today.AddDays(-WindowDays);
        var recent = logs
            .Where(l => l.Date >= cutoff)
            .OrderBy(l => l.Date)
            .ThenBy(l => l.CreatedAtUtc)
            .ToList();

        if (recent.Count < 2)
            return new KmState(current, null, null);

        var first = recent[0];
        var last = recent[^1];
        var span = last.Date.DayNumber - first.Date.DayNumber;
        if (span < MinSpanDays)
            return new KmState(current, null, null);

        var kmPerDay = (last.TotalKm - first.TotalKm) / (double)span;
        var estimate = last.TotalKm + (int)Math.Floor(kmPerDay * (today.DayNumber - last.Date.DayNumber));

        return new KmState(current, estimate > current ? estimate : null, kmPerDay);
    }
}
