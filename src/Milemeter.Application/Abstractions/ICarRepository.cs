using Milemeter.Domain.Entities;

namespace Milemeter.Application.Abstractions;

public interface ICarRepository
{
    Task<List<Car>> ListForUserAsync(Guid userId, CancellationToken ct);
    Task<List<Car>> ListAllAsync(CancellationToken ct);
    Task<Car?> GetForUserAsync(Guid userId, Guid carId, CancellationToken ct);
    void Add(Car car);
    void Remove(Car car);
}
