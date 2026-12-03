using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Common;

namespace Milemeter.Api.Tests.Integration;

public class ScheduleKmTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private DateOnly Today => CairoClock.Today(factory.Clock);

    [Fact]
    public async Task Schedule_uses_latest_fuel_log_km()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 45000, date = Today.AddMonths(-1) })).StatusCode);

        var before = await client.GetAsync($"/api/cars/{carId}/schedule");
        var beforeBody = await before.ReadJsonAsync();
        Assert.Equal(50000, beforeBody.GetProperty("currentKm").GetInt32());
        Assert.False(beforeBody.GetProperty("estimated").GetBoolean());
        Assert.Equal("Ok", (await ItemAsync(client, carId, "engine_oil")).GetProperty("status").GetString());

        var log = await client.PostAsJsonAsync($"/api/cars/{carId}/fuel-logs", LogBody(Today, 55500, confirmJump: true));
        Assert.Equal(HttpStatusCode.Created, log.StatusCode);

        var after = await (await client.GetAsync($"/api/cars/{carId}/schedule")).ReadJsonAsync();
        Assert.Equal(55500, after.GetProperty("currentKm").GetInt32());
        Assert.Equal("Due", (await ItemAsync(client, carId, "engine_oil")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Schedule_uses_estimate_and_flags_it()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/cars/{carId}/fuel-logs", LogBody(Today.AddDays(-40), 11000, confirmJump: true))).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/cars/{carId}/fuel-logs", LogBody(Today.AddDays(-20), 13000, confirmJump: true))).StatusCode);

        var body = await (await client.GetAsync($"/api/cars/{carId}/schedule")).ReadJsonAsync();

        // 2000 km over 20 days is 100 km/day, so today is 13000 + 100 * 20 = 15000.
        Assert.Equal(15000, body.GetProperty("currentKm").GetInt32());
        Assert.True(body.GetProperty("estimated").GetBoolean());
    }

    [Fact]
    public async Task Service_after_reset_with_new_reading_is_accepted()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 200000);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/cars/{carId}/odometer-resets", new { date = Today, newReading = 0 })).StatusCode);
        // Reading 600 today gives total 200600, so a service at reading 500 fits under the current total.
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/cars/{carId}/fuel-logs", LogBody(Today, 600, confirmJump: true))).StatusCode);

        var record = await client.PostAsJsonAsync($"/api/cars/{carId}/services", new
        {
            date = Today,
            km = 500,
            parts = new[] { "engine_oil" },
        });

        Assert.Equal(HttpStatusCode.Created, record.StatusCode);
        Assert.Equal(500, (await record.ReadJsonAsync()).EnumerateArray().Single().GetProperty("km").GetInt32());

        var history = (await (await client.GetAsync($"/api/cars/{carId}/services")).ReadJsonAsync()).EnumerateArray().ToList();
        Assert.Equal(500, history.Single().GetProperty("km").GetInt32());

        var oil = await ItemAsync(client, carId, "engine_oil");
        Assert.Equal(500, oil.GetProperty("lastChangedKm").GetInt32());
    }

    [Fact]
    public async Task Last_change_km_is_reading_after_reset()
    {
        await ScheduleFixtures.PutCatalogAsync(await ScheduleFixtures.SignInAsAdminAsync(factory), ScheduleFixtures.Catalog());
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 200000);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/cars/{carId}/odometer-resets", new { date = Today, newReading = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.Created,
            (await client.PostAsJsonAsync($"/api/cars/{carId}/fuel-logs", LogBody(Today, 600, confirmJump: true))).StatusCode);

        var ok = await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 500, date = Today });
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        Assert.Equal(500, (await ItemAsync(client, carId, "engine_oil")).GetProperty("lastChangedKm").GetInt32());

        var tooHigh = await client.PutAsJsonAsync($"/api/cars/{carId}/parts/engine_oil/last-change", new { km = 700, date = Today });
        Assert.Equal(HttpStatusCode.BadRequest, tooHigh.StatusCode);
        var message = (await tooHigh.ReadJsonAsync()).GetProperty("errors").GetProperty("km")[0].GetString();
        Assert.Contains("600", message);
        Assert.DoesNotContain("200600", message);
    }

    private static object LogBody(DateOnly date, int reading, bool confirmJump = false) =>
        new { date, reading, liters = 40m, fullTank = true, confirmJump };

    private static async Task<JsonElement> ItemAsync(HttpClient client, Guid carId, string partCode)
    {
        var body = await (await client.GetAsync($"/api/cars/{carId}/schedule")).ReadJsonAsync();
        return body.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("partCode").GetString() == partCode);
    }
}
