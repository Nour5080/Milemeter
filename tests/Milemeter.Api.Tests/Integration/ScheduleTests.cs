using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Common;

namespace Milemeter.Api.Tests.Integration;

public class ScheduleTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private DateOnly Today => CairoClock.Today(factory.Clock);

    [Fact]
    public async Task New_car_schedule_is_all_needs_check()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);

        var response = await client.GetAsync($"/api/cars/{carId}/schedule");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.True(body.GetProperty("hasSchedule").GetBoolean());
        var items = body.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        Assert.All(items, i => Assert.Equal("NeedsCheck", i.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Last_change_km_and_date_gives_status()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);
        var lastOn = Today.AddMonths(-1);

        var ok = await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 45000, date = lastOn });
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        var oil = await ItemAsync(client, carId, "engine_oil");
        Assert.Equal("Ok", oil.GetProperty("status").GetString());
        Assert.Equal(45000, oil.GetProperty("lastChangedKm").GetInt32());
        Assert.Equal(lastOn.ToString("yyyy-MM-dd"), oil.GetProperty("lastChangedOn").GetString());
        Assert.Equal(55000, oil.GetProperty("nextDueKm").GetInt32());
        Assert.Equal(5000, oil.GetProperty("remainingKm").GetInt32());
        Assert.Equal(lastOn.AddMonths(12).ToString("yyyy-MM-dd"), oil.GetProperty("nextDueOn").GetString());

        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 41000, date = lastOn });
        Assert.Equal("Upcoming", (await ItemAsync(client, carId, "engine_oil")).GetProperty("status").GetString());

        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 40000, date = lastOn });
        Assert.Equal("Due", (await ItemAsync(client, carId, "engine_oil")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Unknown_last_change_is_needs_check()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);
        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 45000, date = Today.AddMonths(-1) });
        Assert.Equal("Ok", (await ItemAsync(client, carId, "engine_oil")).GetProperty("status").GetString());

        var response = await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { unknown = true });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var oil = await ItemAsync(client, carId, "engine_oil");
        Assert.Equal("NeedsCheck", oil.GetProperty("status").GetString());
        Assert.True(oil.GetProperty("unknown").GetBoolean());
        Assert.Equal(JsonValueKind.Null, oil.GetProperty("lastChangedKm").ValueKind);
    }

    [Fact]
    public async Task Last_change_km_above_current_is_400()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);

        var response = await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 60000, date = Today });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.True(body.GetProperty("errors").TryGetProperty("km", out _));
    }

    [Fact]
    public async Task User_interval_overrides_and_clear_restores_recommended()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);

        var set = await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/interval", new { intervalKm = 5000 });
        Assert.Equal(HttpStatusCode.NoContent, set.StatusCode);
        var overridden = await ItemAsync(client, carId, "engine_oil");
        Assert.Equal(5000, overridden.GetProperty("intervalKm").GetInt32());
        Assert.Equal(10000, overridden.GetProperty("recommendedKm").GetInt32());
        Assert.Equal(12, overridden.GetProperty("intervalMonths").GetInt32());
        Assert.True(overridden.GetProperty("hasUserInterval").GetBoolean());

        var clear = await client.DeleteAsync($"/api/cars/{carId}/parts/engine_oil/interval");
        Assert.Equal(HttpStatusCode.NoContent, clear.StatusCode);
        var restored = await ItemAsync(client, carId, "engine_oil");
        Assert.Equal(10000, restored.GetProperty("intervalKm").GetInt32());
        Assert.False(restored.GetProperty("hasUserInterval").GetBoolean());
    }

    [Fact]
    public async Task Catalog_replace_keeps_user_state()
    {
        var admin = await ScheduleFixtures.SignInAsAdminAsync(factory);
        await ScheduleFixtures.PutCatalogAsync(admin, ScheduleFixtures.Catalog(oilKm: 10000));
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);
        var lastOn = Today.AddMonths(-1);
        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 45000, date = lastOn });
        await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/interval", new { intervalKm = 5000 });

        await ScheduleFixtures.PutCatalogAsync(admin, ScheduleFixtures.Catalog(oilKm: 12000));

        var oil = await ItemAsync(client, carId, "engine_oil");
        Assert.Equal(45000, oil.GetProperty("lastChangedKm").GetInt32());
        Assert.Equal(lastOn.ToString("yyyy-MM-dd"), oil.GetProperty("lastChangedOn").GetString());
        Assert.Equal(5000, oil.GetProperty("intervalKm").GetInt32());
        Assert.True(oil.GetProperty("hasUserInterval").GetBoolean());
        Assert.Equal(12000, oil.GetProperty("recommendedKm").GetInt32());
    }

    [Fact]
    public async Task Other_users_car_schedule_is_404()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var owner = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(owner);
        var stranger = await ScheduleFixtures.SignedInAsync(factory);

        var response = await stranger.GetAsync($"/api/cars/{carId}/schedule");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unmatched_cars_lists_car_without_facts()
    {
        var admin = await ScheduleFixtures.SignInAsAdminAsync(factory);
        await ScheduleFixtures.PutCatalogAsync(admin, ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client);

        var response = await admin.GetAsync("/api/admin/unmatched-cars");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var car = (await response.ReadJsonAsync()).EnumerateArray()
            .Single(c => c.GetProperty("carId").GetGuid() == carId);
        Assert.True(car.GetProperty("hasSchedule").GetBoolean());
        Assert.Contains("timing_belt", car.GetProperty("unconfirmedParts").EnumerateArray().Select(p => p.GetString()));
    }

    [Fact]
    public async Task Unmatched_cars_is_403_for_non_admin()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);

        var response = await client.GetAsync("/api/admin/unmatched-cars");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<JsonElement> ItemAsync(HttpClient client, Guid carId, string partCode)
    {
        var body = await (await client.GetAsync($"/api/cars/{carId}/schedule")).ReadJsonAsync();
        return body.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("partCode").GetString() == partCode);
    }
}
