namespace Milemeter.Application.Common;

public static class CairoClock
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static DateOnly Today(TimeProvider time)
    {
        var local = TimeZoneInfo.ConvertTime(time.GetUtcNow(), Zone);
        return DateOnly.FromDateTime(local.DateTime);
    }
}
