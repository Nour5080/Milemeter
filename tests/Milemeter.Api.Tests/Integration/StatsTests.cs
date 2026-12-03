using System.Net;
using System.Net.Http.Json;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Common;

namespace Milemeter.Api.Tests.Integration;

public class StatsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private DateOnly Today => CairoClock.Today(factory.Clock);

    [Fact]
    public async Task Delete_latest_log_lowers_current_km()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-20), 10400))).StatusCode);
        var latest = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 10800));
        Assert.Equal(HttpStatusCode.Created, latest.StatusCode);
        var latestId = (await latest.ReadJsonAsync()).GetProperty("id").GetGuid();

        var before = await ReadStatsAsync(client, carId);
        Assert.Equal(10800, before.GetProperty("reading").GetInt32());

        var deleted = await client.DeleteAsync($"{LogsUrl(carId)}/{latestId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var after = await ReadStatsAsync(client, carId);
        Assert.Equal(10400, after.GetProperty("reading").GetInt32());
        Assert.Equal(10400, after.GetProperty("totalKm").GetInt32());
    }

    [Fact]
    public async Task Reset_then_log_with_new_reading_is_accepted()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);
        var reset = await client.PostAsJsonAsync($"/api/cars/{carId}/odometer-resets", new { date = Today, newReading = 0 });
        Assert.Equal(HttpStatusCode.Created, reset.StatusCode);
        Assert.Equal(50000, (await reset.ReadJsonAsync()).GetProperty("offset").GetInt32());

        var logged = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today, 100));
        Assert.Equal(HttpStatusCode.Created, logged.StatusCode);

        var stats = await ReadStatsAsync(client, carId);
        Assert.Equal(100, stats.GetProperty("reading").GetInt32());
        Assert.Equal(50100, stats.GetProperty("totalKm").GetInt32());
    }

    [Fact]
    public async Task Stats_show_estimate_and_consumption()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-30), 10000, liters: 40))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 10400, liters: 50))).StatusCode);

        var stats = await ReadStatsAsync(client, carId);

        Assert.Equal(10400, stats.GetProperty("reading").GetInt32());
        Assert.Equal(10400, stats.GetProperty("totalKm").GetInt32());
        // 400 km over 20 days is 20 km/day; the last log was 10 days ago, so 10400 + 200.
        Assert.Equal(10600, stats.GetProperty("estimatedKm").GetInt32());
        Assert.Equal(10600, stats.GetProperty("estimatedReading").GetInt32());
        Assert.Equal(20.0, stats.GetProperty("kmPerDay").GetDouble());
        // 50 L over 400 km is 12.5 L/100 km.
        Assert.Equal(12.5m, stats.GetProperty("lastConsumption").GetDecimal());
        Assert.Equal(12.5m, stats.GetProperty("avgConsumption").GetDecimal());
    }

    private static async Task<System.Text.Json.JsonElement> ReadStatsAsync(HttpClient client, Guid carId)
    {
        var response = await client.GetAsync($"/api/cars/{carId}/stats");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    private static string LogsUrl(Guid carId) => $"/api/cars/{carId}/fuel-logs";

    private static object LogBody(DateOnly date, int reading, decimal? liters = 40, bool fullTank = true, bool confirmJump = false) =>
        new { date, reading, liters, fullTank, confirmJump };
}
