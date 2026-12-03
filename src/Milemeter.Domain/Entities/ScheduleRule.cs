using Milemeter.Domain.Enums;

namespace Milemeter.Domain.Entities;

public class ScheduleRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required FuelType FuelType { get; set; }
    public required string PartCode { get; set; }
    public int? IntervalKm { get; set; }
    public int? IntervalMonths { get; set; }
    public required ConditionKind ConditionKind { get; set; }
    public string? ConditionKey { get; set; }
    public string? ConditionValue { get; set; }
    public required string Source { get; set; }
}
