using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Application.Cars;

public sealed record CarRequest(
    string? Make,
    string? Model,
    int Year,
    FuelType FuelType,
    Transmission Transmission,
    int? EngineSizeCc,
    int CurrentKm);

public sealed record CarDto(
    Guid Id,
    string Make,
    string Model,
    int Year,
    FuelType FuelType,
    Transmission Transmission,
    int? EngineSizeCc,
    int CurrentKm,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public static CarDto From(Car c) => new(
        c.Id, c.Make, c.Model, c.Year, c.FuelType, c.Transmission,
        c.EngineSizeCc, c.CurrentKm, c.CreatedAtUtc, c.UpdatedAtUtc);
}
