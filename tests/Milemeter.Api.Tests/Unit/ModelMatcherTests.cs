using Milemeter.Application.Schedule;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Tests.Unit;

public class ModelMatcherTests
{
    private sealed record Candidate(string Make, string Model, int YearFrom, int YearTo, int? EngineCc, string Tag);

    private static readonly Func<Candidate, (string Make, string Model, int YearFrom, int YearTo, int? EngineCc)> Key =
        c => (c.Make, c.Model, c.YearFrom, c.YearTo, c.EngineCc);

    [Fact]
    public void Narrowest_year_range_wins()
    {
        var candidates = new[]
        {
            new Candidate("Toyota", "Corolla", 2000, 2030, null, "wide"),
            new Candidate("Toyota", "Corolla", 2019, 2021, null, "narrow"),
        };

        var best = ModelMatcher.Best(candidates, MakeCar(year: 2020), Key);

        Assert.Equal("narrow", best?.Tag);
    }

    [Fact]
    public void Engine_within_50cc_matches_and_outside_does_not()
    {
        var candidates = new[] { new Candidate("Toyota", "Corolla", 2015, 2025, 1600, "1.6") };

        Assert.NotNull(ModelMatcher.Best(candidates, MakeCar(engineCc: 1650), Key));
        Assert.NotNull(ModelMatcher.Best(candidates, MakeCar(engineCc: 1550), Key));
        Assert.Null(ModelMatcher.Best(candidates, MakeCar(engineCc: 1700), Key));
        Assert.Null(ModelMatcher.Best(candidates, MakeCar(engineCc: null), Key));
    }

    [Fact]
    public void Make_model_case_insensitive()
    {
        var candidates = new[] { new Candidate(" toyota ", "COROLLA", 2015, 2025, null, "match") };

        var best = ModelMatcher.Best(candidates, MakeCar(), Key);

        Assert.Equal("match", best?.Tag);
    }

    [Fact]
    public void Year_outside_range_does_not_match()
    {
        var candidates = new[] { new Candidate("Toyota", "Corolla", 2000, 2010, null, "old") };

        Assert.Null(ModelMatcher.Best(candidates, MakeCar(year: 2020), Key));
    }

    [Fact]
    public void Tie_prefers_engine_specific_then_first()
    {
        var candidates = new[]
        {
            new Candidate("Toyota", "Corolla", 2015, 2025, null, "generic"),
            new Candidate("Toyota", "Corolla", 2015, 2025, 1600, "specific"),
            new Candidate("Toyota", "Corolla", 2015, 2025, null, "generic-second"),
        };

        var best = ModelMatcher.Best(candidates, MakeCar(), Key);

        Assert.Equal("specific", best?.Tag);
    }

    private static Car MakeCar(int year = 2020, int? engineCc = 1600) => new()
    {
        UserId = Guid.NewGuid(),
        Make = "Toyota",
        Model = "Corolla",
        Year = year,
        FuelType = FuelType.Petrol,
        Transmission = Transmission.Manual,
        EngineSizeCc = engineCc,
        CurrentKm = 20000,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow,
    };
}
