using Milemeter.Application.Catalog;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Schedule;

public static class ScheduleCalculator
{
    private const int UpcomingKm = 1000;
    private const int UpcomingDays = 30;

    public static ScheduleResult Compute(
        Car car,
        CatalogSnapshot catalog,
        IReadOnlyList<CarPart> carParts,
        int currentKm,
        DateOnly today)
    {
        var rules = catalog.Rules.Where(r => r.FuelType == car.FuelType).ToList();
        if (rules.Count == 0)
        {
            return new ScheduleResult(false, []);
        }

        var partsByCode = catalog.Parts.ToDictionary(p => p.Code);
        var stateByCode = carParts.GroupBy(c => c.PartCode).ToDictionary(g => g.Key, g => g.First());
        var seenCodes = new HashSet<string>();
        var items = new List<ScheduleItem>();

        foreach (var rule in rules)
        {
            if (!partsByCode.TryGetValue(rule.PartCode, out var part)) continue;

            if (!ConditionHolds(rule, car, catalog, out var unconfirmed)) continue;
            if (!seenCodes.Add(rule.PartCode)) continue;

            var (recommendedKm, recommendedMonths, source) = ResolveRecommendation(rule, car, catalog);
            stateByCode.TryGetValue(rule.PartCode, out var state);

            items.Add(BuildItem(part, state, recommendedKm, recommendedMonths, source, unconfirmed, currentKm, today));
        }

        items.Sort(CompareItems);
        return new ScheduleResult(true, items);
    }

    private static bool ConditionHolds(ScheduleRule rule, Car car, CatalogSnapshot catalog, out bool unconfirmed)
    {
        unconfirmed = false;

        switch (rule.ConditionKind)
        {
            case ConditionKind.None:
                return true;

            case ConditionKind.CarTransmission:
                return string.Equals(car.Transmission.ToString(), rule.ConditionValue, StringComparison.OrdinalIgnoreCase);

            case ConditionKind.Fact:
                var fact = ModelMatcher.Best(
                    catalog.Facts.Where(f => f.Key == rule.ConditionKey),
                    car,
                    f => (f.Make, f.Model, f.YearFrom, f.YearTo, f.EngineCc));

                string value;
                if (fact is not null)
                {
                    value = fact.Value;
                }
                else
                {
                    value = catalog.FactKeys.FirstOrDefault(k => k.Key == rule.ConditionKey)?.ConservativeValue ?? string.Empty;
                    unconfirmed = true;
                }

                if (!string.Equals(value, rule.ConditionValue, StringComparison.OrdinalIgnoreCase))
                {
                    unconfirmed = false;
                    return false;
                }

                return true;

            default:
                return false;
        }
    }

    private static (int? Km, int? Months, string Source) ResolveRecommendation(ScheduleRule rule, Car car, CatalogSnapshot catalog)
    {
        var over = ModelMatcher.Best(
            catalog.Overrides.Where(o => o.PartCode == rule.PartCode),
            car,
            o => (o.Make, o.Model, o.YearFrom, o.YearTo, o.EngineCc));

        var km = over?.IntervalKm ?? rule.IntervalKm;
        var months = over?.IntervalMonths ?? rule.IntervalMonths;
        var source = over is not null ? over.Source : rule.Source;
        return (km, months, source);
    }

    private static ScheduleItem BuildItem(
        Part part,
        CarPart? state,
        int? recommendedKm,
        int? recommendedMonths,
        string source,
        bool unconfirmed,
        int currentKm,
        DateOnly today)
    {
        var intervalKm = state?.UserIntervalKm ?? recommendedKm;
        var intervalMonths = state?.UserIntervalMonths ?? recommendedMonths;
        var hasUserInterval = state?.UserIntervalKm is not null || state?.UserIntervalMonths is not null;

        int? nextDueKm = null, remainingKm = null;
        DateOnly? nextDueOn = null;
        int? remainingDays = null;

        if (intervalKm is int km && state?.LastChangedKm is int lastKm)
        {
            nextDueKm = lastKm + km;
            remainingKm = nextDueKm - currentKm;
        }

        if (intervalMonths is int months && state?.LastChangedOn is DateOnly lastOn)
        {
            nextDueOn = lastOn.AddMonths(months);
            remainingDays = nextDueOn.Value.DayNumber - today.DayNumber;
        }

        var tracked = nextDueKm is not null || nextDueOn is not null;
        var needsCheck = state is null || state.Unknown || (state.LastChangedKm is null && state.LastChangedOn is null);

        ItemStatus status;
        if (needsCheck || !tracked)
        {
            status = ItemStatus.NeedsCheck;
        }
        else if (remainingKm <= 0 || remainingDays <= 0)
        {
            status = ItemStatus.Due;
        }
        else if (remainingKm <= UpcomingKm || remainingDays <= UpcomingDays)
        {
            status = ItemStatus.Upcoming;
        }
        else
        {
            status = ItemStatus.Ok;
        }

        return new ScheduleItem(
            PartCode: part.Code,
            NameAr: part.NameAr,
            NameEn: part.NameEn,
            Safety: part.Safety,
            IntervalKm: intervalKm,
            IntervalMonths: intervalMonths,
            RecommendedKm: recommendedKm,
            RecommendedMonths: recommendedMonths,
            HasUserInterval: hasUserInterval,
            Source: source,
            Unconfirmed: unconfirmed,
            LastChangedKm: state?.LastChangedKm,
            LastChangedOn: state?.LastChangedOn,
            Unknown: state?.Unknown ?? false,
            Status: status,
            NextDueKm: nextDueKm,
            NextDueOn: nextDueOn,
            RemainingKm: remainingKm,
            RemainingDays: remainingDays);
    }

    private static int CompareItems(ScheduleItem a, ScheduleItem b)
    {
        var byStatus = StatusRank(a.Status).CompareTo(StatusRank(b.Status));
        return byStatus != 0 ? byStatus : StringComparer.OrdinalIgnoreCase.Compare(a.NameEn, b.NameEn);
    }

    private static int StatusRank(ItemStatus status) => status switch
    {
        ItemStatus.Due => 0,
        ItemStatus.NeedsCheck => 1,
        ItemStatus.Upcoming => 2,
        _ => 3,
    };
}
