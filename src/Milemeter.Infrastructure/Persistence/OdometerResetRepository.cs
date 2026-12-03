using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Persistence;

public class OdometerResetRepository(AppDbContext db) : IOdometerResetRepository
{
    public Task<List<OdometerReset>> ListForCarAsync(Guid carId, CancellationToken ct) =>
        db.OdometerResets
            .Where(r => r.CarId == carId)
            .OrderBy(r => r.Date)
            .ThenBy(r => r.CreatedAtUtc)
            .ToListAsync(ct);

    public void Add(OdometerReset reset) => db.OdometerResets.Add(reset);
}
