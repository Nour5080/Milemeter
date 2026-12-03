using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Persistence;

public class CarRepository(AppDbContext db) : ICarRepository
{
    public Task<List<Car>> ListForUserAsync(Guid userId, CancellationToken ct) =>
        db.Cars.Where(c => c.UserId == userId).OrderBy(c => c.CreatedAtUtc).ToListAsync(ct);

    public Task<List<Car>> ListAllAsync(CancellationToken ct) =>
        db.Cars.OrderBy(c => c.CreatedAtUtc).ToListAsync(ct);

    public Task<Car?> GetForUserAsync(Guid userId, Guid carId, CancellationToken ct) =>
        db.Cars.FirstOrDefaultAsync(c => c.Id == carId && c.UserId == userId, ct);

    public void Add(Car car) => db.Cars.Add(car);

    public void Remove(Car car) => db.Cars.Remove(car);
}
