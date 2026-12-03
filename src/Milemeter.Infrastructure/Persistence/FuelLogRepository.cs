using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Persistence;

public class FuelLogRepository(AppDbContext db) : IFuelLogRepository
{
    public Task<List<FuelLog>> ListForCarAsync(Guid carId, CancellationToken ct) =>
        db.FuelLogs
            .Where(f => f.CarId == carId)
            .OrderBy(f => f.Date)
            .ThenBy(f => f.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<FuelLog?> GetAsync(Guid carId, Guid id, CancellationToken ct) =>
        db.FuelLogs.FirstOrDefaultAsync(f => f.CarId == carId && f.Id == id, ct);

    public void Add(FuelLog log) => db.FuelLogs.Add(log);

    public void Remove(FuelLog log) => db.FuelLogs.Remove(log);
}
