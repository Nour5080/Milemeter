using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Cars;

public static class CarRequestValidator
{
    public static Dictionary<string, string[]> Validate(CarRequest r, int currentYear)
    {
        var errors = new Dictionary<string, string[]>();

        AddIfInvalidText(errors, "make", r.Make);
        AddIfInvalidText(errors, "model", r.Model);

        if (r.Year < 1980 || r.Year > currentYear + 1)
            errors["year"] = [$"must be between 1980 and {currentYear + 1}."];

        if (r.CurrentKm < 0 || r.CurrentKm > 2_000_000)
            errors["currentKm"] = ["must be between 0 and 2000000."];

        if (r.FuelType == FuelType.Electric)
        {
            if (r.EngineSizeCc is not null)
                errors["engineSizeCc"] = ["must be empty for electric cars."];
        }
        else if (r.EngineSizeCc is null)
        {
            errors["engineSizeCc"] = ["is required for non-electric cars."];
        }
        else if (r.EngineSizeCc < 600 || r.EngineSizeCc > 8000)
        {
            errors["engineSizeCc"] = ["must be between 600 and 8000."];
        }

        return errors;
    }

    private static void AddIfInvalidText(Dictionary<string, string[]> errors, string key, string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 50)
            errors[key] = ["must be between 1 and 50 characters."];
    }
}
