using Milemeter.Domain.Entities;

namespace Milemeter.Application.Abstractions;

public interface ICarPartRepository
{
    Task<List<CarPart>> ListForCarAsync(Guid carId, CancellationToken ct);
    Task<CarPart?> GetAsync(Guid carId, string partCode, CancellationToken ct);
    void Add(CarPart part);
}
