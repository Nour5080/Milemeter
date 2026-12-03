using Milemeter.Application.Catalog;

namespace Milemeter.Application.Abstractions;

public interface ICatalogRepository
{
    Task<CatalogSnapshot> GetAsync(CancellationToken ct);

    /// <summary>Replaces all catalog rows in a single SaveChanges (atomic).</summary>
    Task ReplaceAsync(CatalogSnapshot catalog, CancellationToken ct);
}
