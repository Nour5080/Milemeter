using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Persistence;

public class ServiceRecordRepository(AppDbContext db) : IServiceRecordRepository
{
    public Task<List<ServiceRecord>> ListForCarAsync(Guid carId, CancellationToken ct) =>
        db.ServiceRecords
            .Where(s => s.CarId == carId)
            .OrderByDescending(s => s.ChangedOn)
            .ThenByDescending(s => s.CreatedAtUtc)
            .ToListAsync(ct);

    public void Add(ServiceRecord record) => db.ServiceRecords.Add(record);
}
