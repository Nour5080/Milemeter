namespace Milemeter.Application.Common;

public static class CairoClock
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static DateOnly Today(TimeProvider time) => DateOf(time.GetUtcNow());

    /// <summary>The Cairo calendar date of an instant.</summary>
    public static DateOnly DateOf(DateTimeOffset instant)
    {
        var local = TimeZoneInfo.ConvertTime(instant, Zone);
        return DateOnly.FromDateTime(local.DateTime);
    }
}
