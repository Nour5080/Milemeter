namespace Milemeter.Domain.Entities;

public class OdometerReset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid CarId { get; set; }
    public required DateOnly Date { get; set; }
    public required int NewReading { get; set; }
    public required int Offset { get; set; }
    public required DateTimeOffset CreatedAtUtc { get; set; }
}
