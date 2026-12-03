namespace Milemeter.Domain.Entities;

public class ModelFact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Make { get; set; }
    public required string Model { get; set; }
    public required int YearFrom { get; set; }
    public required int YearTo { get; set; }
    public int? EngineCc { get; set; }
    public required string Key { get; set; }
    public required string Value { get; set; }
    public required string Source { get; set; }
}
