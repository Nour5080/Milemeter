using Milemeter.Domain.Entities;

namespace Milemeter.Application.Abstractions;

public interface IServiceRecordRepository
{
    /// <summary>Newest ChangedOn first, then CreatedAtUtc descending.</summary>
    Task<List<ServiceRecord>> ListForCarAsync(Guid carId, CancellationToken ct);
    void Add(ServiceRecord record);
}
