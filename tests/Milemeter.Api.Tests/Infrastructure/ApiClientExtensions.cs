using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Milemeter.Application.Common;
using Xunit;

namespace Milemeter.Api.Tests.Infrastructure;

public static class ApiClientExtensions
{
    public static string NewEmail() => $"u{Guid.NewGuid():N}@test.local";

    public static async Task<(string Email, string Token)> RegisterAndVerifyAsync(
        this HttpClient client, ApiFactory factory, string? email = null, string password = "Passw0rd!")
    {
        email = Emails.Normalize(email ?? NewEmail());

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password });
        Assert.Equal(System.Net.HttpStatusCode.Created, register.StatusCode);

        var code = factory.Emails.LastCodeFor(email);
        var verify = await client.PostAsJsonAsync("/api/auth/verify-email", new { email, code });
        Assert.Equal(System.Net.HttpStatusCode.OK, verify.StatusCode);

        var token = (await verify.ReadJsonAsync()).GetProperty("token").GetString()!;
        return (email, token);
    }

    public static HttpClient WithToken(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();
}
