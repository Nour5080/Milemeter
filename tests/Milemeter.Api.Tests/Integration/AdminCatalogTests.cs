using System.Net;
using System.Net.Http.Json;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Catalog;

namespace Milemeter.Api.Tests.Integration;

public class AdminCatalogTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Admin_can_put_and_get_catalog()
    {
        var client = factory.CreateClient();
        var (email, token) = await client.RegisterAndVerifyAsync(factory);
        await factory.MakeAdminAsync(email);
        client.WithToken(token);
        var document = ExampleCatalog.Load();

        var put = await client.PutAsJsonAsync("/api/admin/catalog", document);
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var get = await client.GetAsync("/api/admin/catalog");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var body = await get.ReadJsonAsync();
        Assert.Equal(document.Parts!.Count, body.GetProperty("parts").GetArrayLength());
        Assert.Equal("timing_belt", body.GetProperty("baseSchedules")[0].GetProperty("part").GetString());
    }

    [Fact]
    public async Task Invalid_catalog_is_400_with_all_errors()
    {
        var client = factory.CreateClient();
        var (email, token) = await client.RegisterAndVerifyAsync(factory);
        await factory.MakeAdminAsync(email);
        client.WithToken(token);
        var example = ExampleCatalog.Load();
        var document = new CatalogDocument(
            Parts: example.Parts,
            FactKeys: example.FactKeys,
            BaseSchedules: [new CatalogBaseSchedule("Petrol", "missing_part", 60000, 48, null, "src")],
            ModelFacts: [new CatalogModelFact("Hyundai", "Elantra", 2011, 2016, 1600, "unknownKey", "chain", "src")],
            ModelOverrides: example.ModelOverrides);

        var response = await client.PutAsJsonAsync("/api/admin/catalog", document);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("catalog_invalid", body.GetProperty("code").GetString());
        var errors = body.GetProperty("errors").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("baseSchedules[0].part: unknown part 'missing_part'", errors);
        Assert.Contains("modelFacts[0].key: unknown fact key 'unknownKey'", errors);
    }

    [Fact]
    public async Task Non_admin_is_403()
    {
        var client = factory.CreateClient();
        var (_, token) = await client.RegisterAndVerifyAsync(factory);
        client.WithToken(token);

        var response = await client.PutAsJsonAsync("/api/admin/catalog", ExampleCatalog.Load());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_is_401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/admin/catalog");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
