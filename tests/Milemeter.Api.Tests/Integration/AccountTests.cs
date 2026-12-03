using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Milemeter.Api.Tests.Infrastructure;
using Xunit;
using static Milemeter.Api.Tests.Infrastructure.ApiClientExtensions;

namespace Milemeter.Api.Tests.Integration;

public class AccountTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static object Corolla => new
    {
        make = "Toyota",
        model = "Corolla",
        year = 2020,
        fuelType = "Petrol",
        transmission = "Manual",
        engineSizeCc = 1600,
        currentKm = 50000,
    };

    private static HttpRequestMessage DeleteAccount(string password) =>
        new(HttpMethod.Delete, "/api/me") { Content = JsonContent.Create(new { password }) };

    [Fact]
    public async Task Delete_account_with_wrong_password_is_400()
    {
        var client = factory.CreateClient();
        var (_, token) = await client.RegisterAndVerifyAsync(factory);
        client.WithToken(token);

        var response = await client.SendAsync(DeleteAccount("Wrong0rd!"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        Assert.Equal("invalid_credentials", problem.GetProperty("code").GetString());

        var stillThere = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task Delete_account_removes_everything()
    {
        var client = factory.CreateClient();
        var (_, token) = await client.RegisterAndVerifyAsync(factory);
        client.WithToken(token);

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/cars", Corolla)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/cars", Corolla)).StatusCode);

        var me = await (await client.GetAsync("/api/me")).ReadJsonAsync();
        var id = me.GetProperty("id").GetGuid();

        await factory.WithDbAsync(async db =>
        {
            Assert.Equal(2, await db.Cars.CountAsync(c => c.UserId == id));
            Assert.True(await db.OtpCodes.CountAsync(o => o.UserId == id) >= 1);
        });

        var response = await client.SendAsync(DeleteAccount("Passw0rd!"));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await factory.WithDbAsync(async db =>
        {
            Assert.Equal(0, await db.Users.CountAsync(u => u.Id == id));
            Assert.Equal(0, await db.Cars.CountAsync(c => c.UserId == id));
            Assert.Equal(0, await db.OtpCodes.CountAsync(o => o.UserId == id));
        });
    }

    [Fact]
    public async Task Deleted_account_token_is_401()
    {
        var client = factory.CreateClient();
        var (_, token) = await client.RegisterAndVerifyAsync(factory);
        client.WithToken(token);

        var deleted = await client.SendAsync(DeleteAccount("Passw0rd!"));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var response = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Email_can_register_again_after_delete()
    {
        var client = factory.CreateClient();
        var (email, token) = await client.RegisterAndVerifyAsync(factory);
        client.WithToken(token);

        var deleted = await client.SendAsync(DeleteAccount("Passw0rd!"));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
    }
}
