namespace Milemeter.Application.Schedule;

public record ScheduleItem(
    string PartCode,
    string NameAr,
    string NameEn,
    bool Safety,
    int? IntervalKm,
    int? IntervalMonths,
    int? RecommendedKm,
    int? RecommendedMonths,
    bool HasUserInterval,
    string Source,
    bool Unconfirmed,
    int? LastChangedKm,
    DateOnly? LastChangedOn,
    bool Unknown,
    ItemStatus Status,
    int? NextDueKm,
    DateOnly? NextDueOn,
    int? RemainingKm,
    int? RemainingDays);
