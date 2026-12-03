using Microsoft.Extensions.Time.Testing;
using Milemeter.Application.Catalog;
using Milemeter.Application.Common;
using Milemeter.Application.Schedule;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Tests.Unit;

public class ScheduleCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 3);

    [Fact]
    public void No_rules_for_fuel_type_means_no_schedule()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Diesel, "OIL", km: 10000)]);

        var result = Compute(MakeCar(FuelType.Petrol), catalog, [], 20000);

        Assert.False(result.HasSchedule);
        Assert.Empty(result.Items);
    }

    [Fact]
    public void Transmission_condition_filters_rows()
    {
        var catalog = Snapshot(
            parts: [MakePart("CVT_FLUID", "CVT fluid"), MakePart("OIL", "Engine oil")],
            rules:
            [
                MakeTransRule(FuelType.Petrol, "CVT_FLUID", Transmission.Cvt, km: 60000),
                MakeRule(FuelType.Petrol, "OIL", km: 10000),
            ]);

        var cvt = Compute(MakeCar(transmission: Transmission.Cvt), catalog, [], 20000);
        var manual = Compute(MakeCar(transmission: Transmission.Manual), catalog, [], 20000);

        Assert.Equal(new[] { "CVT_FLUID", "OIL" }, cvt.Items.Select(i => i.PartCode).Order());
        Assert.Equal(new[] { "OIL" }, manual.Items.Select(i => i.PartCode));
    }

    [Fact]
    public void Known_fact_selects_branch_and_is_confirmed()
    {
        var catalog = Snapshot(
            parts: [MakePart("TIMING_BELT", "Timing belt"), MakePart("TIMING_CHAIN", "Timing chain")],
            factKeys: [MakeFactKey("timing", "chain,belt", "belt")],
            rules:
            [
                MakeFactRule(FuelType.Petrol, "TIMING_BELT", "timing", "belt", km: 100000),
                MakeFactRule(FuelType.Petrol, "TIMING_CHAIN", "timing", "chain", km: 200000),
            ],
            facts: [MakeFact("Toyota", "Corolla", 2015, 2025, "timing", "chain")]);

        var result = Compute(MakeCar(year: 2020), catalog, [], 20000);

        var item = Assert.Single(result.Items);
        Assert.Equal("TIMING_CHAIN", item.PartCode);
        Assert.False(item.Unconfirmed);
    }

    [Fact]
    public void Unknown_fact_uses_conservative_and_marks_unconfirmed()
    {
        var catalog = Snapshot(
            parts: [MakePart("TIMING_BELT", "Timing belt"), MakePart("TIMING_CHAIN", "Timing chain"), MakePart("OIL", "Engine oil")],
            factKeys: [MakeFactKey("timing", "chain,belt", "belt")],
            rules:
            [
                MakeFactRule(FuelType.Petrol, "TIMING_BELT", "timing", "belt", km: 100000),
                MakeFactRule(FuelType.Petrol, "TIMING_CHAIN", "timing", "chain", km: 200000),
                MakeRule(FuelType.Petrol, "OIL", km: 10000),
            ]);

        var result = Compute(MakeCar(), catalog, [], 20000);

        Assert.Equal(new[] { "OIL", "TIMING_BELT" }, result.Items.Select(i => i.PartCode).Order());
        Assert.True(result.Items.Single(i => i.PartCode == "TIMING_BELT").Unconfirmed);
        Assert.False(result.Items.Single(i => i.PartCode == "OIL").Unconfirmed);
    }

    [Fact]
    public void Layers_user_over_override_over_base_per_field()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000, months: 6)],
            overrides: [MakeOverride("Toyota", "Corolla", 2015, 2025, "OIL", km: 10000)]);
        var carParts = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedKm = 20000, UserIntervalMonths = 3 } };

        var item = Compute(MakeCar(year: 2020), catalog, carParts, 20000).Items.Single();

        Assert.Equal(10000, item.IntervalKm);
        Assert.Equal(3, item.IntervalMonths);
        Assert.Equal(10000, item.RecommendedKm);
        Assert.Equal(6, item.RecommendedMonths);
        Assert.True(item.HasUserInterval);
    }

    [Fact]
    public void Override_source_wins_when_override_applies()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil"), MakePart("AIR", "Air filter")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000, source: "Base source"), MakeRule(FuelType.Petrol, "AIR", km: 5000, source: "Base source")],
            overrides: [MakeOverride("Toyota", "Corolla", 2015, 2025, "OIL", km: 10000, source: "Override source")]);

        var result = Compute(MakeCar(year: 2020), catalog, [], 20000);

        Assert.Equal("Override source", result.Items.Single(i => i.PartCode == "OIL").Source);
        Assert.Equal("Base source", result.Items.Single(i => i.PartCode == "AIR").Source);
    }

    [Fact]
    public void No_last_change_is_needs_check()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000)]);

        var item = Compute(MakeCar(), catalog, [], 20000).Items.Single();

        Assert.Equal(ItemStatus.NeedsCheck, item.Status);
        Assert.Null(item.NextDueKm);
        Assert.Null(item.RemainingKm);
    }

    [Fact]
    public void Unknown_flag_is_needs_check()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000)]);
        var carParts = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedKm = 10000, Unknown = true } };

        var item = Compute(MakeCar(), catalog, carParts, 12000).Items.Single();

        Assert.Equal(ItemStatus.NeedsCheck, item.Status);
        Assert.True(item.Unknown);
    }

    [Fact]
    public void Due_by_km()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000)]);
        var carParts = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedKm = 10000 } };

        var item = Compute(MakeCar(), catalog, carParts, 15000).Items.Single();

        Assert.Equal(ItemStatus.Due, item.Status);
        Assert.Equal(15000, item.NextDueKm);
        Assert.Equal(0, item.RemainingKm);
    }

    [Fact]
    public void Due_by_months_first()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 50000, months: 6)]);
        var carParts = new[]
        {
            new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedKm = 10000, LastChangedOn = new DateOnly(2026, 6, 1) },
        };

        var item = Compute(MakeCar(), catalog, carParts, 20000).Items.Single();

        Assert.Equal(ItemStatus.Due, item.Status);
        Assert.Equal(new DateOnly(2026, 12, 1), item.NextDueOn);
        Assert.Equal(-2, item.RemainingDays);
        Assert.Equal(40000, item.RemainingKm);
    }

    [Fact]
    public void Upcoming_at_1000_km_and_30_days()
    {
        var kmRule = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000)]);
        var kmState = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedKm = 10000 } };

        var atThousand = Compute(MakeCar(), kmRule, kmState, 14000).Items.Single();
        var atThousandOne = Compute(MakeCar(), kmRule, kmState, 13999).Items.Single();

        Assert.Equal(ItemStatus.Upcoming, atThousand.Status);
        Assert.Equal(1000, atThousand.RemainingKm);
        Assert.Equal(ItemStatus.Ok, atThousandOne.Status);

        var dayRule = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", months: 1)]);
        var dueIn30 = new DateOnly(2027, 1, 2);
        var dueIn31 = new DateOnly(2027, 1, 3);
        var day30State = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedOn = dueIn30.AddMonths(-1) } };
        var day31State = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedOn = dueIn31.AddMonths(-1) } };

        var at30Days = Compute(MakeCar(), dayRule, day30State, 20000).Items.Single();
        var at31Days = Compute(MakeCar(), dayRule, day31State, 20000).Items.Single();

        Assert.Equal(30, at30Days.RemainingDays);
        Assert.Equal(ItemStatus.Upcoming, at30Days.Status);
        Assert.Equal(31, at31Days.RemainingDays);
        Assert.Equal(ItemStatus.Ok, at31Days.Status);
    }

    [Fact]
    public void Date_only_tracks_months_only()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000, months: 6)]);
        var carParts = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedOn = new DateOnly(2026, 9, 1) } };

        var item = Compute(MakeCar(), catalog, carParts, 999999).Items.Single();

        Assert.Equal(new DateOnly(2027, 3, 1), item.NextDueOn);
        Assert.Equal(88, item.RemainingDays);
        Assert.Null(item.NextDueKm);
        Assert.Null(item.RemainingKm);
        Assert.Equal(ItemStatus.Ok, item.Status);
    }

    [Fact]
    public void Km_only_tracks_km_only()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules: [MakeRule(FuelType.Petrol, "OIL", km: 5000, months: 6)]);
        var carParts = new[] { new CarPart { CarId = Guid.NewGuid(), PartCode = "OIL", LastChangedKm = 10000 } };

        var item = Compute(MakeCar(), catalog, carParts, 12000).Items.Single();

        Assert.Equal(15000, item.NextDueKm);
        Assert.Equal(3000, item.RemainingKm);
        Assert.Null(item.NextDueOn);
        Assert.Null(item.RemainingDays);
        Assert.Equal(ItemStatus.Ok, item.Status);
    }

    [Fact]
    public void Items_ordered_by_status_then_name()
    {
        var catalog = Snapshot(
            parts:
            [
                MakePart("ZETA", "Zeta"), MakePart("ALPHA", "Alpha"), MakePart("MID", "Mid"),
                MakePart("BETA", "Beta"), MakePart("GAMMA", "Gamma"),
            ],
            rules:
            [
                MakeRule(FuelType.Petrol, "ZETA", km: 5000),
                MakeRule(FuelType.Petrol, "ALPHA", km: 5000),
                MakeRule(FuelType.Petrol, "MID", km: 5000),
                MakeRule(FuelType.Petrol, "BETA", km: 5000),
                MakeRule(FuelType.Petrol, "GAMMA", km: 5000),
            ]);
        var carParts = new[]
        {
            new CarPart { CarId = Guid.NewGuid(), PartCode = "ZETA", LastChangedKm = 5000 },
            new CarPart { CarId = Guid.NewGuid(), PartCode = "ALPHA", LastChangedKm = 5000 },
            new CarPart { CarId = Guid.NewGuid(), PartCode = "BETA", LastChangedKm = 8000 },
            new CarPart { CarId = Guid.NewGuid(), PartCode = "GAMMA", LastChangedKm = 10000 },
        };

        var result = Compute(MakeCar(), catalog, carParts, 12000);

        Assert.Equal(new[] { "Alpha", "Zeta", "Mid", "Beta", "Gamma" }, result.Items.Select(i => i.NameEn));
        Assert.Equal(
            new[] { ItemStatus.Due, ItemStatus.Due, ItemStatus.NeedsCheck, ItemStatus.Upcoming, ItemStatus.Ok },
            result.Items.Select(i => i.Status));
    }

    [Fact]
    public void First_kept_rule_per_part_code_wins()
    {
        var catalog = Snapshot(
            parts: [MakePart("OIL", "Engine oil")],
            rules:
            [
                MakeRule(FuelType.Petrol, "OIL", km: 5000, source: "First"),
                MakeRule(FuelType.Petrol, "OIL", km: 9000, source: "Second"),
            ]);

        var item = Assert.Single(Compute(MakeCar(), catalog, [], 20000).Items);

        Assert.Equal("First", item.Source);
    }

    private static Car MakeCar(
        FuelType fuel = FuelType.Petrol,
        Transmission transmission = Transmission.Manual,
        int year = 2020,
        int? engineCc = 1600) => new()
    {
        UserId = Guid.NewGuid(),
        Make = "Toyota",
        Model = "Corolla",
        Year = year,
        FuelType = fuel,
        Transmission = transmission,
        EngineSizeCc = engineCc,
        CurrentKm = 20000,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow,
    };

    private static Part MakePart(string code, string nameEn, bool safety = false) => new()
    {
        Code = code,
        NameAr = nameEn + " (ar)",
        NameEn = nameEn,
        Safety = safety,
    };

    private static ScheduleRule MakeRule(FuelType fuel, string partCode, int? km = null, int? months = null, string source = "Base source") => new()
    {
        FuelType = fuel,
        PartCode = partCode,
        IntervalKm = km,
        IntervalMonths = months,
        ConditionKind = ConditionKind.None,
        Source = source,
    };

    private static ScheduleRule MakeTransRule(FuelType fuel, string partCode, Transmission transmission, int? km = null, int? months = null) => new()
    {
        FuelType = fuel,
        PartCode = partCode,
        IntervalKm = km,
        IntervalMonths = months,
        ConditionKind = ConditionKind.CarTransmission,
        ConditionValue = transmission.ToString(),
        Source = "Base source",
    };

    private static ScheduleRule MakeFactRule(FuelType fuel, string partCode, string factKey, string value, int? km = null, int? months = null) => new()
    {
        FuelType = fuel,
        PartCode = partCode,
        IntervalKm = km,
        IntervalMonths = months,
        ConditionKind = ConditionKind.Fact,
        ConditionKey = factKey,
        ConditionValue = value,
        Source = "Base source",
    };

    private static FactKey MakeFactKey(string key, string allowed, string conservative) => new()
    {
        Key = key,
        AllowedValues = allowed,
        ConservativeValue = conservative,
    };

    private static ModelFact MakeFact(string make, string model, int yearFrom, int yearTo, string key, string value, int? engineCc = null) => new()
    {
        Make = make,
        Model = model,
        YearFrom = yearFrom,
        YearTo = yearTo,
        EngineCc = engineCc,
        Key = key,
        Value = value,
        Source = "Fact source",
    };

    private static ModelOverride MakeOverride(string make, string model, int yearFrom, int yearTo, string partCode, int? km = null, int? months = null, string source = "Override source") => new()
    {
        Make = make,
        Model = model,
        YearFrom = yearFrom,
        YearTo = yearTo,
        PartCode = partCode,
        IntervalKm = km,
        IntervalMonths = months,
        Source = source,
    };

    private static CatalogSnapshot Snapshot(
        IEnumerable<Part>? parts = null,
        IEnumerable<FactKey>? factKeys = null,
        IEnumerable<ScheduleRule>? rules = null,
        IEnumerable<ModelFact>? facts = null,
        IEnumerable<ModelOverride>? overrides = null) => new(
            (parts ?? []).ToList(),
            (factKeys ?? []).ToList(),
            (rules ?? []).ToList(),
            (facts ?? []).ToList(),
            (overrides ?? []).ToList());

    private static ScheduleResult Compute(Car car, CatalogSnapshot catalog, IReadOnlyList<CarPart> carParts, int currentKm) =>
        ScheduleCalculator.Compute(car, catalog, carParts, currentKm, Today);
}

public class CairoClockTests
{
    [Fact]
    public void Late_utc_evening_is_next_day_in_cairo()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 3, 22, 30, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 12, 4), CairoClock.Today(time));
    }
}
