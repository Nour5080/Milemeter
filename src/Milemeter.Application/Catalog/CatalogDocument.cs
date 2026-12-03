using System.Text.Json.Serialization;

namespace Milemeter.Application.Catalog;

// Mirrors the catalog JSON contract. Every property is nullable so a missing field
// reaches CatalogValidator and is reported there instead of failing model binding.
public record CatalogDocument(
    List<CatalogPart>? Parts,
    List<CatalogFactKey>? FactKeys,
    List<CatalogBaseSchedule>? BaseSchedules,
    List<CatalogModelFact>? ModelFacts,
    List<CatalogModelOverride>? ModelOverrides);

public record CatalogPart(string? Code, string? NameAr, string? NameEn, bool? Safety);

public record CatalogFactKey(string? Key, List<string>? Values, string? Conservative);

public record CatalogBaseSchedule(
    string? FuelType,
    string? Part,
    int? Km,
    int? Months,
    CatalogCondition? When,
    string? Source);

public record CatalogCondition(
    string? Fact,
    string? Car,
    [property: JsonPropertyName("equals")] string? EqualsValue);

public record CatalogModelFact(
    string? Make,
    string? Model,
    int? YearFrom,
    int? YearTo,
    int? EngineCc,
    string? Key,
    string? Value,
    string? Source);

public record CatalogModelOverride(
    string? Make,
    string? Model,
    int? YearFrom,
    int? YearTo,
    int? EngineCc,
    string? Part,
    int? Km,
    int? Months,
    string? Source);
