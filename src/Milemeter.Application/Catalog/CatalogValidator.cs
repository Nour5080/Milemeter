using System.Text.RegularExpressions;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Catalog;

/// <summary>Checks a catalog document and returns every problem found (empty list = valid).</summary>
public static class CatalogValidator
{
    private static readonly Regex PartCodePattern = new(@"^[a-z0-9_]+\z", RegexOptions.CultureInvariant);

    public static List<string> Validate(CatalogDocument doc)
    {
        var errors = new List<string>();
        var parts = doc.Parts ?? [];
        var factKeys = doc.FactKeys ?? [];

        var partCodes = ValidateParts(parts, errors);
        var facts = ValidateFactKeys(factKeys, errors);

        var schedules = doc.BaseSchedules ?? [];
        for (var i = 0; i < schedules.Count; i++)
            ValidateSchedule($"baseSchedules[{i}]", schedules[i], partCodes, facts, errors);

        var modelFacts = doc.ModelFacts ?? [];
        for (var i = 0; i < modelFacts.Count; i++)
            ValidateModelFact(i, modelFacts[i], facts, errors);

        var overrides = doc.ModelOverrides ?? [];
        for (var i = 0; i < overrides.Count; i++)
            ValidateOverride(i, overrides[i], partCodes, errors);

        return errors;
    }

    private static HashSet<string> ValidateParts(List<CatalogPart> parts, List<string> errors)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            var at = $"parts[{i}]";

            if (string.IsNullOrWhiteSpace(p.Code))
                errors.Add($"{at}.code: required");
            else
            {
                if (p.Code.Length > 40)
                    errors.Add($"{at}.code: must be at most 40 characters");
                if (!PartCodePattern.IsMatch(p.Code))
                    errors.Add($"{at}.code: may contain only a-z, 0-9 and _");
                if (!codes.Add(p.Code))
                    errors.Add($"{at}.code: duplicate code '{p.Code}'");
            }

            if (string.IsNullOrWhiteSpace(p.NameAr))
                errors.Add($"{at}.nameAr: required");
            if (string.IsNullOrWhiteSpace(p.NameEn))
                errors.Add($"{at}.nameEn: required");
            if (p.Safety is null)
                errors.Add($"{at}.safety: required");
        }

        return codes;
    }

    private static Dictionary<string, HashSet<string>> ValidateFactKeys(List<CatalogFactKey> factKeys, List<string> errors)
    {
        // key -> allowed values (exact, case-sensitive).
        var facts = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (var i = 0; i < factKeys.Count; i++)
        {
            var f = factKeys[i];
            var at = $"factKeys[{i}]";

            if (string.IsNullOrWhiteSpace(f.Key))
                errors.Add($"{at}.key: required");
            else if (facts.ContainsKey(f.Key))
                errors.Add($"{at}.key: duplicate key '{f.Key}'");

            var values = f.Values ?? [];
            if (values.Count == 0)
                errors.Add($"{at}.values: must not be empty");
            if (values.Any(v => string.IsNullOrWhiteSpace(v) || v.Contains(',')))
                errors.Add($"{at}.values: each value must be non-empty and contain no comma");

            if (string.IsNullOrWhiteSpace(f.Conservative))
                errors.Add($"{at}.conservative: required");
            else if (!values.Contains(f.Conservative, StringComparer.Ordinal))
                errors.Add($"{at}.conservative: must be one of the values");

            if (!string.IsNullOrWhiteSpace(f.Key) && !facts.ContainsKey(f.Key))
                facts[f.Key] = new HashSet<string>(values, StringComparer.Ordinal);
        }

        return facts;
    }

    private static void ValidateSchedule(
        string at,
        CatalogBaseSchedule s,
        HashSet<string> partCodes,
        Dictionary<string, HashSet<string>> facts,
        List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(s.FuelType))
            errors.Add($"{at}.fuelType: required");
        else if (CatalogMapper.CanonicalName<FuelType>(s.FuelType) is null)
            errors.Add($"{at}.fuelType: unknown fuel type '{s.FuelType}'");

        if (string.IsNullOrWhiteSpace(s.Part))
            errors.Add($"{at}.part: required");
        else if (!partCodes.Contains(s.Part))
            errors.Add($"{at}.part: unknown part '{s.Part}'");

        CheckInterval(at, s.Km, s.Months, errors);

        if (s.When is not null)
            CheckCondition($"{at}.when", s.When, facts, errors);

        CheckSource(at, s.Source, errors);
    }

    private static void CheckCondition(
        string at,
        CatalogCondition when,
        Dictionary<string, HashSet<string>> facts,
        List<string> errors)
    {
        var hasFact = !string.IsNullOrWhiteSpace(when.Fact);
        var hasCar = !string.IsNullOrWhiteSpace(when.Car);
        if (hasFact == hasCar)
        {
            errors.Add($"{at}: exactly one of fact or car is required");
            return;
        }

        if (string.IsNullOrWhiteSpace(when.EqualsValue))
        {
            errors.Add($"{at}.equals: required");
            return;
        }

        if (hasCar)
        {
            if (when.Car != "transmission")
                errors.Add($"{at}.car: only 'transmission' is allowed");
            else if (CatalogMapper.CanonicalName<Transmission>(when.EqualsValue) is null)
                errors.Add($"{at}.equals: unknown transmission '{when.EqualsValue}'");
            return;
        }

        if (!facts.TryGetValue(when.Fact!, out var allowed))
            errors.Add($"{at}.fact: unknown fact key '{when.Fact}'");
        else if (!allowed.Contains(when.EqualsValue))
            errors.Add($"{at}.equals: '{when.EqualsValue}' is not one of the values of '{when.Fact}'");
    }

    private static void ValidateModelFact(
        int i,
        CatalogModelFact f,
        Dictionary<string, HashSet<string>> facts,
        List<string> errors)
    {
        var at = $"modelFacts[{i}]";
        CheckVehicle(at, f.Make, f.Model, f.YearFrom, f.YearTo, f.EngineCc, errors);

        HashSet<string>? allowed = null;
        if (string.IsNullOrWhiteSpace(f.Key))
            errors.Add($"{at}.key: required");
        else if (!facts.TryGetValue(f.Key, out allowed))
            errors.Add($"{at}.key: unknown fact key '{f.Key}'");

        if (string.IsNullOrWhiteSpace(f.Value))
            errors.Add($"{at}.value: required");
        else if (allowed is not null && !allowed.Contains(f.Value))
            errors.Add($"{at}.value: '{f.Value}' is not one of the values of '{f.Key}'");

        CheckSource(at, f.Source, errors);
    }

    private static void ValidateOverride(
        int i,
        CatalogModelOverride o,
        HashSet<string> partCodes,
        List<string> errors)
    {
        var at = $"modelOverrides[{i}]";
        CheckVehicle(at, o.Make, o.Model, o.YearFrom, o.YearTo, o.EngineCc, errors);

        if (string.IsNullOrWhiteSpace(o.Part))
            errors.Add($"{at}.part: required");
        else if (!partCodes.Contains(o.Part))
            errors.Add($"{at}.part: unknown part '{o.Part}'");

        CheckInterval(at, o.Km, o.Months, errors);
        CheckSource(at, o.Source, errors);
    }

    private static void CheckVehicle(
        string at,
        string? make,
        string? model,
        int? yearFrom,
        int? yearTo,
        int? engineCc,
        List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(make))
            errors.Add($"{at}.make: required");
        if (string.IsNullOrWhiteSpace(model))
            errors.Add($"{at}.model: required");

        if (yearFrom is null)
            errors.Add($"{at}.yearFrom: required");
        else if (yearFrom < 1980 || yearFrom > 2100)
            errors.Add($"{at}.yearFrom: must be between 1980 and 2100");

        if (yearTo is null)
            errors.Add($"{at}.yearTo: required");
        else if (yearTo < 1980 || yearTo > 2100)
            errors.Add($"{at}.yearTo: must be between 1980 and 2100");

        if (yearFrom is not null && yearTo is not null && yearFrom > yearTo)
            errors.Add($"{at}.yearFrom: must not be greater than yearTo");

        if (engineCc is not null && (engineCc < 600 || engineCc > 8000))
            errors.Add($"{at}.engineCc: must be between 600 and 8000");
    }

    private static void CheckInterval(string at, int? km, int? months, List<string> errors)
    {
        if (km is null && months is null)
            errors.Add($"{at}.km: at least one of km or months is required");

        if (km is not null && (km < 100 || km > 500000))
            errors.Add($"{at}.km: must be between 100 and 500000");

        if (months is not null && (months < 1 || months > 240))
            errors.Add($"{at}.months: must be between 1 and 240");
    }

    private static void CheckSource(string at, string? source, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(source))
            errors.Add($"{at}.source: required");
    }
}
