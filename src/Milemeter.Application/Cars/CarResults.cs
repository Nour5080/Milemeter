namespace Milemeter.Application.Cars;

public abstract record CarResult
{
    public sealed record Saved(CarDto Car) : CarResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : CarResult;
    public sealed record NotFound : CarResult;
    public sealed record KmDecreased : CarResult;
}
