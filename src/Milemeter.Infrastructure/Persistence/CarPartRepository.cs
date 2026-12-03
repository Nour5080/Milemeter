using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Persistence;

public class CarPartRepository(AppDbContext db) : ICarPartRepository
{
    public Task<List<CarPart>> ListForCarAsync(Guid carId, CancellationToken ct) =>
        db.CarParts.Where(p => p.CarId == carId).ToListAsync(ct);

    public Task<CarPart?> GetAsync(Guid carId, string partCode, CancellationToken ct) =>
        db.CarParts.FirstOrDefaultAsync(p => p.CarId == carId && p.PartCode == partCode, ct);

    public void Add(CarPart part) => db.CarParts.Add(part);
}
