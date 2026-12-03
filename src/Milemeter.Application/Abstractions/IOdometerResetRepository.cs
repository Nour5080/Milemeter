using Milemeter.Domain.Entities;

namespace Milemeter.Application.Abstractions;

public interface IOdometerResetRepository
{
    /// <summary>Date ascending, then CreatedAtUtc ascending.</summary>
    Task<List<OdometerReset>> ListForCarAsync(Guid carId, CancellationToken ct);
    void Add(OdometerReset reset);
}
