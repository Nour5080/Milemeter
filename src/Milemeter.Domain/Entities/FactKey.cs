namespace Milemeter.Domain.Entities;

public class FactKey
{
    public required string Key { get; set; }
    public required string AllowedValues { get; set; }
    public required string ConservativeValue { get; set; }
}
