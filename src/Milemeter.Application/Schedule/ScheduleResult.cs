namespace Milemeter.Application.Schedule;

public record ScheduleResult(bool HasSchedule, List<ScheduleItem> Items);
