using Milemeter.Domain.Enums;

namespace Milemeter.Application.Schedule;

public sealed record ScheduleDto(Guid CarId, int CurrentKm, bool Estimated, bool HasSchedule, List<ScheduleItemDto> Items);

public sealed record ScheduleItemDto(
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
    string Status,
    int? NextDueKm,
    DateOnly? NextDueOn,
    int? RemainingKm,
    int? RemainingDays);

public sealed record LastChangeRequest(int? Km, DateOnly? Date, bool Unknown);

public sealed record IntervalRequest(int? IntervalKm, int? IntervalMonths);

public sealed record ServiceRequest(DateOnly Date, int Km, List<string>? Parts);

public sealed record ServiceRecordDto(Guid Id, string PartCode, DateOnly ChangedOn, int Km);

public sealed record UnmatchedCarDto(
    Guid CarId,
    string Make,
    string Model,
    int Year,
    int? EngineSizeCc,
    FuelType FuelType,
    bool HasSchedule,
    List<string> UnconfirmedParts);
