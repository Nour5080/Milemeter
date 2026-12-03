using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;

namespace Milemeter.Infrastructure.Persistence;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new UniqueConstraintViolationException(ex);
        }
    }
}
