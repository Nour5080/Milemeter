using System.Net;
using System.Net.Http.Json;
using Milemeter.Api.Tests.Infrastructure;
using Milemeter.Application.Common;

namespace Milemeter.Api.Tests.Integration;

public class FuelLogTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private DateOnly Today => CairoClock.Today(factory.Clock);

    [Fact]
    public async Task Add_log_and_list_newest_first()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);

        var older = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-20), 10100));
        Assert.Equal(HttpStatusCode.Created, older.StatusCode);
        var newer = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-5), 10300));
        Assert.Equal(HttpStatusCode.Created, newer.StatusCode);

        var response = await client.GetAsync(LogsUrl(carId));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = (await response.ReadJsonAsync()).EnumerateArray().ToList();
        Assert.Equal(2, list.Count);
        Assert.Equal(10300, list[0].GetProperty("reading").GetInt32());
        Assert.Equal(10100, list[1].GetProperty("reading").GetInt32());
        Assert.Equal(Today.AddDays(-5).ToString("yyyy-MM-dd"), list[0].GetProperty("date").GetString());
        Assert.Equal(40m, list[0].GetProperty("liters").GetDecimal());
        Assert.True(list[0].GetProperty("fullTank").GetBoolean());
    }

    [Fact]
    public async Task Log_in_future_is_400()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);

        var response = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(1), 10100));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("date", out _));
    }

    [Fact]
    public async Task Lower_than_previous_is_km_out_of_order()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-20), 10400))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 10800))).StatusCode);

        var response = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-5), 10500));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("km_out_of_order", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Older_log_must_fit_between_neighbours()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-20), 10400))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today, 10600))).StatusCode);

        var tooHigh = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 10900));
        Assert.Equal(HttpStatusCode.BadRequest, tooHigh.StatusCode);
        Assert.Equal("km_out_of_order", (await tooHigh.ReadJsonAsync()).GetProperty("code").GetString());

        var fits = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 10500));
        Assert.Equal(HttpStatusCode.Created, fits.StatusCode);
    }

    [Fact]
    public async Task Jump_is_409_with_numbers_then_confirm_saves()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 50000);

        // Car stored km is dated today, so one day later 2000 km is a jump.
        var jump = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today, 52000));

        Assert.Equal(HttpStatusCode.Conflict, jump.StatusCode);
        var problem = await jump.ReadJsonAsync();
        Assert.Equal("km_jump_unconfirmed", problem.GetProperty("code").GetString());
        Assert.Equal(50000, problem.GetProperty("previousReading").GetInt32());
        Assert.Equal(Today.ToString("yyyy-MM-dd"), problem.GetProperty("previousDate").GetString());
        Assert.Equal(52000, problem.GetProperty("reading").GetInt32());
        Assert.Equal(1, problem.GetProperty("days").GetInt32());
        Assert.Equal(2000.0, problem.GetProperty("kmPerDay").GetDouble());

        var confirmed = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today, 52000, confirmJump: true));
        Assert.Equal(HttpStatusCode.Created, confirmed.StatusCode);
    }

    [Fact]
    public async Task Edit_log_rechecks_order()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-20), 10400))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 10800))).StatusCode);
        var added = await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-5), 11000));
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var logId = (await added.ReadJsonAsync()).GetProperty("id").GetGuid();

        var lower = await client.PutAsJsonAsync($"{LogsUrl(carId)}/{logId}", LogBody(Today.AddDays(-5), 10000));
        Assert.Equal(HttpStatusCode.BadRequest, lower.StatusCode);
        Assert.Equal("km_out_of_order", (await lower.ReadJsonAsync()).GetProperty("code").GetString());

        var higher = await client.PutAsJsonAsync($"{LogsUrl(carId)}/{logId}", LogBody(Today.AddDays(-5), 11200));
        Assert.Equal(HttpStatusCode.OK, higher.StatusCode);
        Assert.Equal(11200, (await higher.ReadJsonAsync()).GetProperty("reading").GetInt32());
    }

    [Fact]
    public async Task Reset_dated_before_latest_log_is_400()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-5), 10100))).StatusCode);

        var response = await client.PostAsJsonAsync(ResetsUrl(carId), new { date = Today.AddDays(-10), newReading = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("reset_before_existing_data", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Second_reset_stores_the_delta_so_reading_becomes_new_value()
    {
        var client = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(client, currentKm: 10000);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-20), 10000))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(ResetsUrl(carId), new { date = Today.AddDays(-15), newReading = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync(LogsUrl(carId), LogBody(Today.AddDays(-10), 500))).StatusCode);

        // Total is 10500 and the reading is 500 before the second reset, so the stored delta is 400.
        var second = await client.PostAsJsonAsync(ResetsUrl(carId), new { date = Today.AddDays(-5), newReading = 100 });

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        var reset = await second.ReadJsonAsync();
        Assert.Equal(100, reset.GetProperty("newReading").GetInt32());
        Assert.Equal(400, reset.GetProperty("offset").GetInt32());

        var stats = await (await client.GetAsync($"/api/cars/{carId}/stats")).ReadJsonAsync();
        Assert.Equal(100, stats.GetProperty("reading").GetInt32());
        Assert.Equal(10500, stats.GetProperty("totalKm").GetInt32());
    }

    [Fact]
    public async Task Other_users_car_fuel_is_404()
    {
        var owner = await ScheduleFixtures.SignedInAsync(factory);
        var carId = await ScheduleFixtures.CreateCarAsync(owner, currentKm: 10000);
        var stranger = await ScheduleFixtures.SignedInAsync(factory);

        var post = await stranger.PostAsJsonAsync(LogsUrl(carId), LogBody(Today, 10100));
        var list = await stranger.GetAsync(LogsUrl(carId));

        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
    }

    private static string LogsUrl(Guid carId) => $"/api/cars/{carId}/fuel-logs";

    private static string ResetsUrl(Guid carId) => $"/api/cars/{carId}/odometer-resets";

    private static object LogBody(DateOnly date, int reading, decimal? liters = 40, bool fullTank = true, bool confirmJump = false) =>
        new { date, reading, liters, fullTank, confirmJump };
}
