using System.Net;
using System.Net.Http.Json;
using Milemeter.Api.Tests.Infrastructure;
using Xunit;
using static Milemeter.Api.Tests.Infrastructure.ApiClientExtensions;

namespace Milemeter.Api.Tests.Integration;

public class PasswordResetTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Forgot_unknown_email_is_202_and_sends_nothing()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.DoesNotContain(factory.Emails.Sent, m => m.To == email);
    }

    [Fact]
    public async Task Reset_with_code_changes_password()
    {
        var client = factory.CreateClient();
        var (email, _) = await client.RegisterAndVerifyAsync(factory);

        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.Accepted, forgot.StatusCode);
        var code = factory.Emails.LastCodeFor(email);

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code, newPassword = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task Reset_kills_old_tokens()
    {
        var client = factory.CreateClient();
        var (email, token) = await client.RegisterAndVerifyAsync(factory);

        var before = await factory.CreateClient().WithToken(token).GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var code = factory.Emails.LastCodeFor(email);
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code, newPassword = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var after = await factory.CreateClient().WithToken(token).GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Reset_marks_unverified_email_verified()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var code = factory.Emails.LastCodeFor(email);
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code, newPassword = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Reset_with_weak_new_password_is_400_and_code_still_usable()
    {
        var client = factory.CreateClient();
        var (email, _) = await client.RegisterAndVerifyAsync(factory);

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var code = factory.Emails.LastCodeFor(email);

        var weak = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code, newPassword = "short" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code, newPassword = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
    }

    [Fact]
    public async Task Reset_wrong_code_five_times_locks()
    {
        var client = factory.CreateClient();
        var (email, _) = await client.RegisterAndVerifyAsync(factory);

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var code = factory.Emails.LastCodeFor(email);
        var wrong = code[..5] + (code[5] == '0' ? '1' : '0');

        for (var i = 1; i <= 4; i++)
        {
            var attempt = await client.PostAsJsonAsync("/api/auth/reset-password",
                new { email, code = wrong, newPassword = "NewPassw0rd" });
            Assert.Equal(HttpStatusCode.BadRequest, attempt.StatusCode);
            Assert.Equal("otp_invalid", (await attempt.ReadJsonAsync()).GetProperty("code").GetString());
        }

        var fifth = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code = wrong, newPassword = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.BadRequest, fifth.StatusCode);
        Assert.Equal("otp_locked", (await fifth.ReadJsonAsync()).GetProperty("code").GetString());

        var right = await client.PostAsJsonAsync("/api/auth/reset-password",
            new { email, code, newPassword = "NewPassw0rd" });
        Assert.Equal(HttpStatusCode.BadRequest, right.StatusCode);
        Assert.Equal("otp_locked", (await right.ReadJsonAsync()).GetProperty("code").GetString());
    }
}
