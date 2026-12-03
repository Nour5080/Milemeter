using Milemeter.Domain.Enums;

namespace Milemeter.Domain.Entities;

public class Car
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid UserId { get; set; }
    public required string Make { get; set; }
    public required string Model { get; set; }
    public required int Year { get; set; }
    public required FuelType FuelType { get; set; }
    public required Transmission Transmission { get; set; }
    public int? EngineSizeCc { get; set; }
    public required int CurrentKm { get; set; }
    public required DateTimeOffset CreatedAtUtc { get; set; }
    public required DateTimeOffset UpdatedAtUtc { get; set; }
    public User User { get; set; } = null!;

    public bool CanChangeKmTo(int km) => km >= CurrentKm;
}
