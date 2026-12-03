using Milemeter.Domain.Entities;

namespace Milemeter.Application.Abstractions;

public interface IFuelLogRepository
{
    /// <summary>Date ascending, then CreatedAtUtc ascending.</summary>
    Task<List<FuelLog>> ListForCarAsync(Guid carId, CancellationToken ct);
    Task<FuelLog?> GetAsync(Guid carId, Guid id, CancellationToken ct);
    void Add(FuelLog log);
    void Remove(FuelLog log);
}
