using Milemeter.Application.Abstractions;

namespace Milemeter.Application.Catalog;

public class CatalogService(ICatalogRepository catalog)
{
    public async Task<CatalogDocument> GetAsync(CancellationToken ct)
    {
        var snapshot = await catalog.GetAsync(ct);
        return CatalogMapper.ToDocument(snapshot);
    }

    /// <summary>Validates and, only when there are no errors, replaces the whole catalog. Returns every error found.</summary>
    public async Task<List<string>> ReplaceAsync(CatalogDocument doc, CancellationToken ct)
    {
        var errors = CatalogValidator.Validate(doc);
        if (errors.Count > 0)
            return errors;

        await catalog.ReplaceAsync(CatalogMapper.ToSnapshot(doc), ct);
        return errors;
    }
}
