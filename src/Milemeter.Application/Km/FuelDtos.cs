namespace Milemeter.Application.Km;

public sealed record FuelLogRequest(DateOnly Date, int Reading, decimal? Liters, bool FullTank, bool ConfirmJump);

public sealed record FuelLogDto(Guid Id, DateOnly Date, int Reading, decimal? Liters, bool FullTank);

public sealed record ResetRequest(DateOnly Date, int NewReading);

public sealed record OdometerResetDto(Guid Id, DateOnly Date, int NewReading, int Offset);

public sealed record CarStatsDto(
    int Reading,
    int TotalKm,
    int? EstimatedKm,
    int? EstimatedReading,
    double? KmPerDay,
    decimal? LastConsumption,
    decimal? AvgConsumption);
