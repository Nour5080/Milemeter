namespace Milemeter.Domain.Entities;

public class CarPart
{
    public required Guid CarId { get; set; }
    public required string PartCode { get; set; }
    public int? LastChangedKm { get; set; }
    public DateOnly? LastChangedOn { get; set; }
    public bool Unknown { get; set; }
    public int? UserIntervalKm { get; set; }
    public int? UserIntervalMonths { get; set; }
}
