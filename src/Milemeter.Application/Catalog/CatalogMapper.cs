using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Catalog;

// Expects a document that has passed CatalogValidator.
public static class CatalogMapper
{
    public static CatalogSnapshot ToSnapshot(CatalogDocument doc)
    {
        var parts = (doc.Parts ?? []).Select(p => new Part
        {
            Code = p.Code!,
            NameAr = p.NameAr!,
            NameEn = p.NameEn!,
            Safety = p.Safety!.Value,
        }).ToList();

        var factKeys = (doc.FactKeys ?? []).Select(f => new FactKey
        {
            Key = f.Key!,
            AllowedValues = string.Join(",", f.Values!),
            ConservativeValue = f.Conservative!,
        }).ToList();

        var rules = (doc.BaseSchedules ?? []).Select(ToRule).ToList();

        var facts = (doc.ModelFacts ?? []).Select(f => new ModelFact
        {
            Make = f.Make!,
            Model = f.Model!,
            YearFrom = f.YearFrom!.Value,
            YearTo = f.YearTo!.Value,
            EngineCc = f.EngineCc,
            Key = f.Key!,
            Value = f.Value!,
            Source = f.Source!,
        }).ToList();

        var overrides = (doc.ModelOverrides ?? []).Select(o => new ModelOverride
        {
            Make = o.Make!,
            Model = o.Model!,
            YearFrom = o.YearFrom!.Value,
            YearTo = o.YearTo!.Value,
            EngineCc = o.EngineCc,
            PartCode = o.Part!,
            IntervalKm = o.Km,
            IntervalMonths = o.Months,
            Source = o.Source!,
        }).ToList();

        return new CatalogSnapshot(parts, factKeys, rules, facts, overrides);
    }

    public static CatalogDocument ToDocument(CatalogSnapshot snapshot) => new(
        Parts: snapshot.Parts.Select(p => new CatalogPart(p.Code, p.NameAr, p.NameEn, p.Safety)).ToList(),
        FactKeys: snapshot.FactKeys.Select(f => new CatalogFactKey(
            f.Key,
            f.AllowedValues.Split(',').ToList(),
            f.ConservativeValue)).ToList(),
        BaseSchedules: snapshot.Rules.Select(ToBaseSchedule).ToList(),
        ModelFacts: snapshot.Facts.Select(f => new CatalogModelFact(
            f.Make, f.Model, f.YearFrom, f.YearTo, f.EngineCc, f.Key, f.Value, f.Source)).ToList(),
        ModelOverrides: snapshot.Overrides.Select(o => new CatalogModelOverride(
            o.Make, o.Model, o.YearFrom, o.YearTo, o.EngineCc, o.PartCode, o.IntervalKm, o.IntervalMonths, o.Source))
            .ToList());

    /// <summary>Returns the canonical enum name matching <paramref name="name"/> case-insensitively, or null.</summary>
    internal static string? CanonicalName<TEnum>(string? name) where TEnum : struct, Enum =>
        name is null
            ? null
            : Enum.GetNames<TEnum>().FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));

    private static ScheduleRule ToRule(CatalogBaseSchedule s)
    {
        var rule = new ScheduleRule
        {
            FuelType = Enum.Parse<FuelType>(CanonicalName<FuelType>(s.FuelType)!),
            PartCode = s.Part!,
            IntervalKm = s.Km,
            IntervalMonths = s.Months,
            ConditionKind = ConditionKind.None,
            Source = s.Source!,
        };

        if (s.When is null)
            return rule;

        if (s.When.Car is not null)
        {
            rule.ConditionKind = ConditionKind.CarTransmission;
            rule.ConditionValue = CanonicalName<Transmission>(s.When.EqualsValue);
        }
        else
        {
            rule.ConditionKind = ConditionKind.Fact;
            rule.ConditionKey = s.When.Fact;
            rule.ConditionValue = s.When.EqualsValue;
        }

        return rule;
    }

    private static CatalogBaseSchedule ToBaseSchedule(ScheduleRule rule)
    {
        var when = rule.ConditionKind switch
        {
            ConditionKind.CarTransmission => new CatalogCondition(null, "transmission", rule.ConditionValue),
            ConditionKind.Fact => new CatalogCondition(rule.ConditionKey, null, rule.ConditionValue),
            _ => null,
        };

        return new CatalogBaseSchedule(
            rule.FuelType.ToString(),
            rule.PartCode,
            rule.IntervalKm,
            rule.IntervalMonths,
            when,
            rule.Source);
    }
}
