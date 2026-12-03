namespace Milemeter.Application.Schedule;

public abstract record ScheduleCommandResult
{
    public sealed record Ok : ScheduleCommandResult;
    public sealed record NotFound : ScheduleCommandResult;
    public sealed record UnknownPart(string Code) : ScheduleCommandResult;
    public sealed record Invalid(Dictionary<string, string[]> Errors) : ScheduleCommandResult;
    public sealed record Problem(string Code, string Title) : ScheduleCommandResult;
    public sealed record Recorded(List<ServiceRecordDto> Records) : ScheduleCommandResult;
}
