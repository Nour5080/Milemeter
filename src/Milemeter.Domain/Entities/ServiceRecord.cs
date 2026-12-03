namespace Milemeter.Domain.Entities;

public class ServiceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid CarId { get; set; }
    public required string PartCode { get; set; }
    public required DateOnly ChangedOn { get; set; }
    public required int Km { get; set; }
    public required DateTimeOffset CreatedAtUtc { get; set; }
}
