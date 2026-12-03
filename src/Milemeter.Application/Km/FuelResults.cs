namespace Milemeter.Application.Km;

public abstract record FuelResult
{
    public sealed record Saved(FuelLogDto Log) : FuelResult;
    public sealed record Deleted : FuelResult;
    public sealed record NotFound : FuelResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : FuelResult;
    public sealed record OutOfOrder : FuelResult;
    public sealed record JumpUnconfirmed(int PreviousReading, DateOnly PreviousDate, int Reading, int Days, double KmPerDay) : FuelResult;
    public sealed record ResetSaved(OdometerResetDto Reset) : FuelResult;
    public sealed record ResetBeforeExistingData : FuelResult;
}
