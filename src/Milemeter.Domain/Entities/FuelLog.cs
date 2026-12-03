namespace Milemeter.Domain.Entities;

public class FuelLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid CarId { get; set; }
    public required DateOnly Date { get; set; }
    public required int TotalKm { get; set; }
    public decimal? Liters { get; set; }
    public required bool FullTank { get; set; }
    public required DateTimeOffset CreatedAtUtc { get; set; }
}
