using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Common;

namespace Milemeter.Api.Tests.Integration;

public class ServicesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private DateOnly Today => CairoClock.Today(factory.Clock);

    [Fact]
    public async Task Record_service_updates_status_and_history()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);
        // Last change 13 months ago: the 12-month interval has already passed, so it is Due.
        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 40000, date = Today.AddMonths(-13) });
        Assert.Equal("Due", (await OilAsync(client, carId)).GetProperty("status").GetString());

        var record = await client.PostAsJsonAsync($"/api/cars/{carId}/services", new
        {
            date = Today,
            km = 50000,
            parts = new[] { "engine_oil" },
        });

        Assert.Equal(HttpStatusCode.Created, record.StatusCode);
        var created = (await record.ReadJsonAsync()).EnumerateArray().ToList();
        Assert.Single(created);
        Assert.Equal("engine_oil", created[0].GetProperty("partCode").GetString());
        Assert.Equal(50000, created[0].GetProperty("km").GetInt32());

        var oil = await OilAsync(client, carId);
        Assert.Equal("Ok", oil.GetProperty("status").GetString());
        Assert.Equal(60000, oil.GetProperty("nextDueKm").GetInt32());

        var history = await client.GetAsync($"/api/cars/{carId}/services");
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        var list = (await history.ReadJsonAsync()).EnumerateArray().ToList();
        Assert.Single(list);
        Assert.Equal("engine_oil", list[0].GetProperty("partCode").GetString());
        Assert.Equal(Today.ToString("yyyy-MM-dd"), list[0].GetProperty("changedOn").GetString());
        Assert.Equal(50000, list[0].GetProperty("km").GetInt32());
    }

    [Fact]
    public async Task Service_in_future_is_400()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);

        var response = await client.PostAsJsonAsync($"/api/cars/{carId}/services", new
        {
            date = Today.AddDays(1),
            km = 50000,
            parts = new[] { "engine_oil" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("service_date_in_future", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Service_km_below_previous_change_is_400()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);
        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 40000, date = Today.AddMonths(-1) });

        var response = await client.PostAsJsonAsync($"/api/cars/{carId}/services", new
        {
            date = Today,
            km = 30000,
            parts = new[] { "engine_oil" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("service_km_out_of_range", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Unknown_part_is_400()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);

        var response = await client.PostAsJsonAsync($"/api/cars/{carId}/services", new
        {
            date = Today,
            km = 50000,
            parts = new[] { "no_such_part" },
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("unknown_part", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    private static async Task<JsonElement> OilAsync(HttpClient client, Guid carId)
    {
        var body = await (await client.GetAsync($"/api/cars/{carId}/schedule")).ReadJsonAsync();
        return body.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("partCode").GetString() == "engine_oil");
    }
}
