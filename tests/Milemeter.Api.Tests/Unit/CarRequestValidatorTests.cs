using Milemeter.Application.Cars;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Api.Tests.Unit;

public class CarRequestValidatorTests
{
    private const int CurrentYear = 2026;

    private static CarRequest Valid() => new(
        Make: "Toyota",
        Model: "Corolla",
        Year: 2020,
        FuelType: FuelType.Petrol,
        Transmission: Transmission.Manual,
        EngineSizeCc: 1600,
        CurrentKm: 50000);

    [Fact]
    public void Valid_request_has_no_errors()
    {
        Assert.Empty(CarRequestValidator.Validate(Valid(), CurrentYear));
    }

    [Fact]
    public void Year_1979_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { Year = 1979 }, CurrentYear);
        Assert.Contains("year", errors.Keys);
    }

    [Fact]
    public void Year_2028_is_an_error_when_current_year_is_2026()
    {
        var errors = CarRequestValidator.Validate(Valid() with { Year = 2028 }, CurrentYear);
        Assert.Contains("year", errors.Keys);
    }

    [Fact]
    public void Year_2027_is_allowed_when_current_year_is_2026()
    {
        Assert.Empty(CarRequestValidator.Validate(Valid() with { Year = 2027 }, CurrentYear));
    }

    [Fact]
    public void Negative_km_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { CurrentKm = -1 }, CurrentYear);
        Assert.Contains("currentKm", errors.Keys);
    }

    [Fact]
    public void Km_above_2_000_000_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { CurrentKm = 2_000_001 }, CurrentYear);
        Assert.Contains("currentKm", errors.Keys);
    }

    [Fact]
    public void Petrol_without_engine_size_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { EngineSizeCc = null }, CurrentYear);
        Assert.Contains("engineSizeCc", errors.Keys);
    }

    [Fact]
    public void Electric_with_engine_size_is_an_error()
    {
        var request = Valid() with { FuelType = FuelType.Electric, EngineSizeCc = 1600 };
        var errors = CarRequestValidator.Validate(request, CurrentYear);
        Assert.Contains("engineSizeCc", errors.Keys);
    }

    [Fact]
    public void Electric_without_engine_size_is_allowed()
    {
        var request = Valid() with { FuelType = FuelType.Electric, EngineSizeCc = null };
        Assert.Empty(CarRequestValidator.Validate(request, CurrentYear));
    }

    [Fact]
    public void Empty_make_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { Make = "   " }, CurrentYear);
        Assert.Contains("make", errors.Keys);
    }

    [Fact]
    public void Make_longer_than_50_chars_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { Make = new string('a', 51) }, CurrentYear);
        Assert.Contains("make", errors.Keys);
    }

    [Fact]
    public void Model_longer_than_50_chars_is_an_error()
    {
        var errors = CarRequestValidator.Validate(Valid() with { Model = new string('a', 51) }, CurrentYear);
        Assert.Contains("model", errors.Keys);
    }
}
