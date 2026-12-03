using System.Net;
using System.Net.Http.Json;
using Milemeter.Api.Tests.Infrastructure;
using Xunit;
using static Milemeter.Api.Tests.Infrastructure.ApiClientExtensions;

namespace Milemeter.Api.Tests.Integration;

public class RegisterVerifyLoginTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Register_sends_code_and_returns_201()
    {
        var client = factory.CreateClient();
        var email = NewEmail();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.ReadJsonAsync();
        Assert.True(json.GetProperty("emailSent").GetBoolean());
        Assert.Single(factory.Emails.Sent, m => m.To == email);
    }

    [Fact]
    public async Task Register_race_on_same_email_returns_409_for_one()
    {
        var client = factory.CreateClient();
        var body = new { email = NewEmail(), password = "Passw0rd!" };

        var r = await Task.WhenAll(
            client.PostAsJsonAsync("/api/auth/register", body),
            client.PostAsJsonAsync("/api/auth/register", body));

        var statuses = r.Select(x => x.StatusCode).OrderBy(s => (int)s).ToArray();
        Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }, statuses);

        var conflict = r.Single(x => x.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("email_taken", (await conflict.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Register_normalises_email_and_rejects_duplicate()
    {
        var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/auth/register", new { email = " Nour@Gmail.com ", password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", new { email = "NOUR@gmail.com", password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("email_taken", (await duplicate.ReadJsonAsync()).GetProperty("code").GetString());

        var code = factory.Emails.LastCodeFor("nour@gmail.com");
        var verify = await client.PostAsJsonAsync("/api/auth/verify-email", new { email = "nour@gmail.com", code });
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "nour@gmail.com", password = "Passw0rd!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Register_with_weak_password_is_400()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { email = NewEmail(), password = "short1" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_when_mail_fails_keeps_account()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        factory.Emails.FailNext = true;

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.False((await register.ReadJsonAsync()).GetProperty("emailSent").GetBoolean());

        var resend = await client.PostAsJsonAsync("/api/auth/resend-verification", new { email });
        Assert.Equal(HttpStatusCode.Accepted, resend.StatusCode);
        Assert.Single(factory.Emails.Sent, m => m.To == email);
    }

    [Fact]
    public async Task Login_before_verify_is_403()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Passw0rd!" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("email_not_verified", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Verify_with_right_code_returns_token()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });
        var code = factory.Emails.LastCodeFor(email);

        var verify = await client.PostAsJsonAsync("/api/auth/verify-email", new { email, code });

        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var token = (await verify.ReadJsonAsync()).GetProperty("token").GetString()!;

        var me = await factory.CreateClient().WithToken(token).GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(email, (await me.ReadJsonAsync()).GetProperty("email").GetString());
    }

    [Fact]
    public async Task Verify_with_wrong_code_returns_tries_left()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });
        var code = factory.Emails.LastCodeFor(email);
        var wrong = code == "000000" ? "111111" : "000000";

        var response = await client.PostAsJsonAsync("/api/auth/verify-email", new { email, code = wrong });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = await response.ReadJsonAsync();
        Assert.Equal("otp_invalid", json.GetProperty("code").GetString());
        Assert.Equal(4, json.GetProperty("triesLeft").GetInt32());
    }

    [Fact]
    public async Task Verify_unknown_email_is_otp_invalid()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/verify-email", new { email = NewEmail(), code = "123456" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("otp_invalid", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Resend_too_soon_is_429()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Passw0rd!" });

        var response = await client.PostAsJsonAsync("/api/auth/resend-verification", new { email });

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var json = await response.ReadJsonAsync();
        Assert.Equal("otp_cooldown", json.GetProperty("code").GetString());
        Assert.True(json.GetProperty("retryAfterSeconds").GetInt32() > 0);
    }

    [Fact]
    public async Task Login_wrong_password_is_401()
    {
        var client = factory.CreateClient();
        var (email, _) = await client.RegisterAndVerifyAsync(factory);

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong123" });
        var unknownEmail = await client.PostAsJsonAsync("/api/auth/login", new { email = NewEmail(), password = "Wrong123" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal("invalid_credentials", (await wrongPassword.ReadJsonAsync()).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal("invalid_credentials", (await unknownEmail.ReadJsonAsync()).GetProperty("code").GetString());
    }
}
