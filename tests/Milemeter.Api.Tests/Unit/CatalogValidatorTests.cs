using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Catalog;

namespace Milemeter.Api.Tests.Unit;

public class CatalogValidatorTests
{
    [Fact]
    public void Valid_document_has_no_errors()
    {
        Assert.Empty(CatalogValidator.Validate(ValidDocument()));
    }

    [Fact]
    public void Example_file_is_valid()
    {
        Assert.Empty(CatalogValidator.Validate(ExampleCatalog.Load()));
    }

    [Fact]
    public void Null_lists_are_treated_as_empty()
    {
        Assert.Empty(CatalogValidator.Validate(new CatalogDocument(null, null, null, null, null)));
    }

    [Fact]
    public void Errors_are_collected_not_stopped_at_first()
    {
        var doc = ValidDocument() with
        {
            Parts = [Part() with { NameEn = null }],
            ModelOverrides = [Override() with { Part = "nope" }],
        };

        var errors = CatalogValidator.Validate(doc);

        Assert.Contains("parts[0].nameEn: required", errors);
        Assert.Contains("modelOverrides[0].part: unknown part 'nope'", errors);
    }

    [Fact]
    public void Part_code_is_required()
    {
        Assert.Contains("parts[0].code: required",
            CatalogValidator.Validate(ValidDocument() with { Parts = [Part() with { Code = null }] }));
    }

    [Fact]
    public void Part_code_is_at_most_40_characters()
    {
        Assert.Contains("parts[0].code: must be at most 40 characters",
            CatalogValidator.Validate(ValidDocument() with { Parts = [Part(new string('a', 41))] }));
    }

    [Fact]
    public void Part_code_may_contain_only_lowercase_letters_digits_and_underscore()
    {
        Assert.Contains("parts[0].code: may contain only a-z, 0-9 and _",
            CatalogValidator.Validate(ValidDocument() with { Parts = [Part("Engine Oil")] }));
    }

    [Fact]
    public void Part_codes_are_unique()
    {
        Assert.Contains("parts[1].code: duplicate code 'engine_oil'",
            CatalogValidator.Validate(ValidDocument() with { Parts = [Part(), Part()] }));
    }

    [Fact]
    public void Part_names_are_required()
    {
        var errors = CatalogValidator.Validate(ValidDocument() with
        {
            Parts = [Part() with { NameAr = "", NameEn = " " }],
        });

        Assert.Contains("parts[0].nameAr: required", errors);
        Assert.Contains("parts[0].nameEn: required", errors);
    }

    [Fact]
    public void Part_safety_is_required()
    {
        Assert.Contains("parts[0].safety: required",
            CatalogValidator.Validate(ValidDocument() with { Parts = [Part() with { Safety = null }] }));
    }

    [Fact]
    public void Fact_key_is_required()
    {
        Assert.Contains("factKeys[0].key: required",
            CatalogValidator.Validate(ValidDocument() with { FactKeys = [FactKey() with { Key = null }] }));
    }

    [Fact]
    public void Fact_keys_are_unique()
    {
        Assert.Contains("factKeys[1].key: duplicate key 'timingDrive'",
            CatalogValidator.Validate(ValidDocument() with { FactKeys = [FactKey(), FactKey()] }));
    }

    [Fact]
    public void Fact_values_must_not_be_empty()
    {
        Assert.Contains("factKeys[0].values: must not be empty",
            CatalogValidator.Validate(ValidDocument() with { FactKeys = [FactKey() with { Values = [] }] }));
    }

    [Fact]
    public void Fact_values_must_not_contain_commas()
    {
        Assert.Contains("factKeys[0].values: each value must be non-empty and contain no comma",
            CatalogValidator.Validate(ValidDocument() with { FactKeys = [FactKey() with { Values = ["a,b"] }] }));
    }

    [Fact]
    public void Conservative_value_must_be_one_of_values()
    {
        Assert.Contains("factKeys[0].conservative: must be one of the values",
            CatalogValidator.Validate(ValidDocument() with { FactKeys = [FactKey() with { Conservative = "gear" }] }));
    }

    [Fact]
    public void Schedule_fuel_type_must_be_known()
    {
        Assert.Contains("baseSchedules[0].fuelType: unknown fuel type 'Gasoline'",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { FuelType = "Gasoline" }],
            }));
    }

    [Fact]
    public void Schedule_fuel_type_is_matched_case_insensitively()
    {
        Assert.Empty(CatalogValidator.Validate(ValidDocument() with
        {
            BaseSchedules = [Schedule() with { FuelType = "petrol" }],
        }));
    }

    [Fact]
    public void Schedule_part_must_exist()
    {
        Assert.Contains("baseSchedules[0].part: unknown part 'x'",
            CatalogValidator.Validate(ValidDocument() with { BaseSchedules = [Schedule() with { Part = "x" }] }));
    }

    [Fact]
    public void Schedule_needs_km_or_months()
    {
        Assert.Contains("baseSchedules[0].km: at least one of km or months is required",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { Km = null, Months = null }],
            }));
    }

    [Theory]
    [InlineData(99)]
    [InlineData(500001)]
    public void Schedule_km_is_between_100_and_500000(int km)
    {
        Assert.Contains("baseSchedules[0].km: must be between 100 and 500000",
            CatalogValidator.Validate(ValidDocument() with { BaseSchedules = [Schedule() with { Km = km }] }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(241)]
    public void Schedule_months_is_between_1_and_240(int months)
    {
        Assert.Contains("baseSchedules[0].months: must be between 1 and 240",
            CatalogValidator.Validate(ValidDocument() with { BaseSchedules = [Schedule() with { Months = months }] }));
    }

    [Fact]
    public void Schedule_when_needs_exactly_one_of_fact_or_car()
    {
        Assert.Contains("baseSchedules[0].when: exactly one of fact or car is required",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { When = new CatalogCondition(null, null, "belt") }],
            }));
    }

    [Fact]
    public void Schedule_when_car_must_be_transmission()
    {
        Assert.Contains("baseSchedules[0].when.car: only 'transmission' is allowed",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { When = new CatalogCondition(null, "fuel", "Automatic") }],
            }));
    }

    [Fact]
    public void Schedule_when_car_equals_must_be_a_transmission()
    {
        Assert.Contains("baseSchedules[0].when.equals: unknown transmission 'Hybrid'",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { When = new CatalogCondition(null, "transmission", "Hybrid") }],
            }));
    }

    [Fact]
    public void Schedule_when_car_transmission_is_valid()
    {
        Assert.Empty(CatalogValidator.Validate(ValidDocument() with
        {
            BaseSchedules = [Schedule() with { When = new CatalogCondition(null, "transmission", "cvt") }],
        }));
    }

    [Fact]
    public void Schedule_when_fact_must_exist()
    {
        Assert.Contains("baseSchedules[0].when.fact: unknown fact key 'nope'",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { When = new CatalogCondition("nope", null, "belt") }],
            }));
    }

    [Fact]
    public void Schedule_when_fact_equals_must_be_an_allowed_value()
    {
        Assert.Contains("baseSchedules[0].when.equals: 'wheel' is not one of the values of 'timingDrive'",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { When = new CatalogCondition("timingDrive", null, "wheel") }],
            }));
    }

    [Fact]
    public void Schedule_when_equals_is_required()
    {
        Assert.Contains("baseSchedules[0].when.equals: required",
            CatalogValidator.Validate(ValidDocument() with
            {
                BaseSchedules = [Schedule() with { When = new CatalogCondition("timingDrive", null, null) }],
            }));
    }

    [Fact]
    public void Schedule_source_is_required()
    {
        Assert.Contains("baseSchedules[0].source: required",
            CatalogValidator.Validate(ValidDocument() with { BaseSchedules = [Schedule() with { Source = " " }] }));
    }

    [Fact]
    public void Model_fact_key_must_exist()
    {
        Assert.Contains("modelFacts[0].key: unknown fact key 'nope'",
            CatalogValidator.Validate(ValidDocument() with { ModelFacts = [Fact() with { Key = "nope" }] }));
    }

    [Fact]
    public void Model_fact_value_must_be_an_allowed_value()
    {
        Assert.Contains("modelFacts[0].value: 'wheel' is not one of the values of 'timingDrive'",
            CatalogValidator.Validate(ValidDocument() with { ModelFacts = [Fact() with { Value = "wheel" }] }));
    }

    [Fact]
    public void Model_fact_years_are_between_1980_and_2100()
    {
        var errors = CatalogValidator.Validate(ValidDocument() with
        {
            ModelFacts = [Fact() with { YearFrom = 1979, YearTo = 2101 }],
        });

        Assert.Contains("modelFacts[0].yearFrom: must be between 1980 and 2100", errors);
        Assert.Contains("modelFacts[0].yearTo: must be between 1980 and 2100", errors);
    }

    [Fact]
    public void Model_fact_year_from_must_not_exceed_year_to()
    {
        Assert.Contains("modelFacts[0].yearFrom: must not be greater than yearTo",
            CatalogValidator.Validate(ValidDocument() with
            {
                ModelFacts = [Fact() with { YearFrom = 2020, YearTo = 2010 }],
            }));
    }

    [Fact]
    public void Model_fact_engine_cc_is_between_600_and_8000_when_present()
    {
        Assert.Contains("modelFacts[0].engineCc: must be between 600 and 8000",
            CatalogValidator.Validate(ValidDocument() with { ModelFacts = [Fact() with { EngineCc = 599 }] }));

        Assert.Empty(CatalogValidator.Validate(ValidDocument() with { ModelFacts = [Fact() with { EngineCc = null }] }));
    }

    [Fact]
    public void Model_fact_source_is_required()
    {
        Assert.Contains("modelFacts[0].source: required",
            CatalogValidator.Validate(ValidDocument() with { ModelFacts = [Fact() with { Source = null }] }));
    }

    [Fact]
    public void Override_part_must_exist()
    {
        Assert.Contains("modelOverrides[0].part: unknown part 'x'",
            CatalogValidator.Validate(ValidDocument() with { ModelOverrides = [Override() with { Part = "x" }] }));
    }

    [Fact]
    public void Override_needs_km_or_months()
    {
        Assert.Contains("modelOverrides[0].km: at least one of km or months is required",
            CatalogValidator.Validate(ValidDocument() with
            {
                ModelOverrides = [Override() with { Km = null, Months = null }],
            }));
    }

    [Fact]
    public void Override_months_is_between_1_and_240()
    {
        Assert.Contains("modelOverrides[0].months: must be between 1 and 240",
            CatalogValidator.Validate(ValidDocument() with { ModelOverrides = [Override() with { Months = 300 }] }));
    }

    [Fact]
    public void Override_years_and_source_are_checked()
    {
        var errors = CatalogValidator.Validate(ValidDocument() with
        {
            ModelOverrides = [Override() with { YearFrom = null, Source = "" }],
        });

        Assert.Contains("modelOverrides[0].yearFrom: required", errors);
        Assert.Contains("modelOverrides[0].source: required", errors);
    }

    private static CatalogPart Part(string code = "engine_oil") =>
        new(code, "زيت المحرك", "Engine oil", true);

    private static CatalogFactKey FactKey(string key = "timingDrive") =>
        new(key, ["belt", "chain"], "belt");

    private static CatalogBaseSchedule Schedule() =>
        new("Petrol", "engine_oil", 10000, 12, null, "src");

    private static CatalogModelFact Fact() =>
        new("Hyundai", "Elantra", 2011, 2016, 1600, "timingDrive", "chain", "src");

    private static CatalogModelOverride Override() =>
        new("Toyota", "Corolla", 2014, 2019, null, "engine_oil", 10000, null, "src");

    private static CatalogDocument ValidDocument() => new(
        Parts: [Part(), Part("brake_pads")],
        FactKeys: [FactKey()],
        BaseSchedules: [Schedule() with { When = new CatalogCondition("timingDrive", null, "belt") }],
        ModelFacts: [Fact()],
        ModelOverrides: [Override()]);
}
