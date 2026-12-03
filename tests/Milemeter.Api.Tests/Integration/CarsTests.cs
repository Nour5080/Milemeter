using System.Net;
using System.Net.Http.Json;
using Milemeter.Api.Tests.Infrastructure;
using Xunit;
using static Milemeter.Api.Tests.Infrastructure.ApiClientExtensions;

namespace Milemeter.Api.Tests.Integration;

public class CarsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static object Corolla(int km = 50000) => new
    {
        make = "Toyota",
        model = "Corolla",
        year = 2020,
        fuelType = "Petrol",
        transmission = "Manual",
        engineSizeCc = 1600,
        currentKm = km,
    };

    private async Task<HttpClient> SignedInClientAsync()
    {
        var client = factory.CreateClient();
        var (_, token) = await client.RegisterAndVerifyAsync(factory);
        return client.WithToken(token);
    }

    [Fact]
    public async Task Add_two_cars_and_list_them()
    {
        var client = await SignedInClientAsync();

        var first = await client.PostAsJsonAsync("/api/cars", Corolla());
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.NotNull(first.Headers.Location);

        var second = await client.PostAsJsonAsync("/api/cars", new
        {
            make = "Honda",
            model = "Civic",
            year = 2018,
            fuelType = "Electric",
            transmission = "Automatic",
            currentKm = 1000,
        });
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.NotNull(second.Headers.Location);

        var list = await client.GetAsync("/api/cars");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(2, (await list.ReadJsonAsync()).GetArrayLength());
    }

    [Fact]
    public async Task Update_car()
    {
        var client = await SignedInClientAsync();
        var created = (await (await client.PostAsJsonAsync("/api/cars", Corolla())).ReadJsonAsync());
        var id = created.GetProperty("id").GetGuid();
        var createdAt = created.GetProperty("createdAtUtc").GetDateTimeOffset();

        factory.Clock.Advance(TimeSpan.FromMinutes(1));
        var response = await client.PutAsJsonAsync($"/api/cars/{id}", Corolla(km: 60000));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.ReadJsonAsync();
        Assert.Equal(60000, json.GetProperty("currentKm").GetInt32());
        Assert.True(json.GetProperty("updatedAtUtc").GetDateTimeOffset() > createdAt);
    }

    [Fact]
    public async Task Update_with_lower_km_is_400()
    {
        var client = await SignedInClientAsync();
        var created = await (await client.PostAsJsonAsync("/api/cars", Corolla(km: 50000))).ReadJsonAsync();
        var id = created.GetProperty("id").GetGuid();

        var response = await client.PutAsJsonAsync($"/api/cars/{id}", Corolla(km: 40000));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("km_decreased", (await response.ReadJsonAsync()).GetProperty("code").GetString());

        var fetched = await (await client.GetAsync($"/api/cars/{id}")).ReadJsonAsync();
        Assert.Equal(50000, fetched.GetProperty("currentKm").GetInt32());
    }

    [Fact]
    public async Task Other_users_car_is_404()
    {
        var owner = await SignedInClientAsync();
        var created = await (await owner.PostAsJsonAsync("/api/cars", Corolla(km: 50000))).ReadJsonAsync();
        var id = created.GetProperty("id").GetGuid();

        var intruder = await SignedInClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await intruder.GetAsync($"/api/cars/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.PutAsJsonAsync($"/api/cars/{id}", Corolla(km: 90000))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.DeleteAsync($"/api/cars/{id}")).StatusCode);

        var stillOwned = await (await owner.GetAsync($"/api/cars/{id}")).ReadJsonAsync();
        Assert.Equal(50000, stillOwned.GetProperty("currentKm").GetInt32());
        Assert.Equal("Toyota", stillOwned.GetProperty("make").GetString());
    }

    [Fact]
    public async Task Delete_car()
    {
        var client = await SignedInClientAsync();
        var created = await (await client.PostAsJsonAsync("/api/cars", Corolla())).ReadJsonAsync();
        var id = created.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/cars/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/cars/{id}")).StatusCode);
    }

    [Fact]
    public async Task Cars_require_auth()
    {
        var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/cars")).StatusCode);
    }
}
