using System.Text.Json;
using Milemeter.Application.Catalog;

namespace Milemeter.Api.Tests.Infrastructure;

public static class ExampleCatalog
{
    public static CatalogDocument Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "seed", "catalog.example.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<CatalogDocument>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
