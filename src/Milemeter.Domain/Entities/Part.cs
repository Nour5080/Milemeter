namespace Milemeter.Domain.Entities;

public class Part
{
    public required string Code { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public bool Safety { get; set; }
}
