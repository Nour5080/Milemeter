using Microsoft.EntityFrameworkCore;
using Milemeter.Application.Abstractions;
using Milemeter.Application.Catalog;
using Milemeter.Domain.Entities;

namespace Milemeter.Infrastructure.Persistence;

public class CatalogRepository(AppDbContext db) : ICatalogRepository
{
    public async Task<CatalogSnapshot> GetAsync(CancellationToken ct)
    {
        var parts = await db.Parts.AsNoTracking().ToListAsync(ct);
        var factKeys = await db.FactKeys.AsNoTracking().ToListAsync(ct);
        var rules = await db.ScheduleRules.AsNoTracking().ToListAsync(ct);
        var facts = await db.ModelFacts.AsNoTracking().ToListAsync(ct);
        var overrides = await db.ModelOverrides.AsNoTracking().ToListAsync(ct);
        return new CatalogSnapshot(parts, factKeys, rules, facts, overrides);
    }

    public async Task ReplaceAsync(CatalogSnapshot catalog, CancellationToken ct)
    {
        db.Parts.RemoveRange(await db.Parts.ToListAsync(ct));
        db.FactKeys.RemoveRange(await db.FactKeys.ToListAsync(ct));
        db.ScheduleRules.RemoveRange(await db.ScheduleRules.ToListAsync(ct));
        db.ModelFacts.RemoveRange(await db.ModelFacts.ToListAsync(ct));
        db.ModelOverrides.RemoveRange(await db.ModelOverrides.ToListAsync(ct));

        db.Parts.AddRange(catalog.Parts);
        db.FactKeys.AddRange(catalog.FactKeys);
        db.ScheduleRules.AddRange(catalog.Rules);
        db.ModelFacts.AddRange(catalog.Facts);
        db.ModelOverrides.AddRange(catalog.Overrides);

        await db.SaveChangesAsync(ct);
    }
}
