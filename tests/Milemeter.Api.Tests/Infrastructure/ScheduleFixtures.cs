using System.Net;
using System.Net.Http.Json;
using Milemeter.Application.Catalog;
using Xunit;

namespace Milemeter.Api.Tests.Infrastructure;

public static class ScheduleFixtures
{
    /// <summary>Small catalog: engine oil on every petrol car, timing belt only when the timing drive is a belt.</summary>
    public static CatalogDocument Catalog(int oilKm = 10000) => new(
        Parts:
        [
            new CatalogPart("engine_oil", "زيت المحرك", "Engine oil", true),
            new CatalogPart("timing_belt", "سير التوقيت", "Timing belt", true),
        ],
        FactKeys: [new CatalogFactKey("timingDrive", ["belt", "chain"], "belt")],
        BaseSchedules:
        [
            new CatalogBaseSchedule("Petrol", "engine_oil", oilKm, 12, null, "https://example.test/oil"),
            new CatalogBaseSchedule(
                "Petrol",
                "timing_belt",
                60000,
                48,
                new CatalogCondition("timingDrive", null, "belt"),
                "https://example.test/timing"),
        ],
        ModelFacts: [],
        ModelOverrides: []);

    public static async Task<HttpClient> SignedInAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        var (_, token) = await client.RegisterAndVerifyAsync(factory);
        return client.WithToken(token);
    }

    public static async Task<HttpClient> SignInAsAdminAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        var (email, token) = await client.RegisterAndVerifyAsync(factory);
        await factory.MakeAdminAsync(email);
        return client.WithToken(token);
    }

    public static async Task PutCatalogAsync(HttpClient admin, CatalogDocument document)
    {
        var response = await admin.PutAsJsonAsync("/api/admin/catalog", document);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public static async Task<Guid> CreateCarAsync(HttpClient client, int currentKm = 50000)
    {
        var response = await client.PostAsJsonAsync("/api/cars", new
        {
            make = "Toyota",
            model = "Corolla",
            year = 2020,
            fuelType = "Petrol",
            transmission = "Manual",
            engineSizeCc = 1600,
            currentKm,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.ReadJsonAsync()).GetProperty("id").GetGuid();
    }
}
