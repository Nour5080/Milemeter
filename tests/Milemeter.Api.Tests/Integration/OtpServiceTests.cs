using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Milemeter.Application.Auth;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;
using Milemeter.Api.Tests.Infrastructure;
using Xunit;

namespace Milemeter.Api.Tests.Integration;

public class OtpServiceTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Send_stores_hash_not_code()
    {
        var user = await NewUserAsync();

        await SendAsync(user);

        var code = factory.Emails.LastCodeFor(user.Email);
        var row = await RowAsync(user);
        Assert.NotEqual(code, row.CodeHash);
        Assert.Equal(64, row.CodeHash.Length);
    }

    [Fact]
    public async Task Resend_within_60s_is_cooling_down()
    {
        var user = await NewUserAsync();
        await SendAsync(user);

        factory.Clock.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal<OtpSendResult>(new OtpSendResult.CoolingDown(1), await SendAsync(user));

        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal<OtpSendResult>(new OtpSendResult.Sent(), await SendAsync(user));
    }

    [Fact]
    public async Task Resend_replaces_old_code()
    {
        var user = await NewUserAsync();
        await SendAsync(user);
        var firstCode = factory.Emails.LastCodeFor(user.Email);

        factory.Clock.Advance(TimeSpan.FromSeconds(60));
        await SendAsync(user);
        var secondCode = factory.Emails.LastCodeFor(user.Email);

        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Invalid(4), await CheckAsync(user, firstCode));
        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Valid(), await CheckAsync(user, secondCode));
    }

    [Fact]
    public async Task Wrong_code_counts_down_then_locks()
    {
        var user = await NewUserAsync();
        await SendAsync(user);
        var code = factory.Emails.LastCodeFor(user.Email);
        var wrong = WrongCode(code);

        for (var i = 1; i <= 3; i++)
            Assert.Equal<OtpCheckResult>(new OtpCheckResult.Invalid(5 - i), await CheckAsync(user, wrong));

        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Invalid(1), await CheckAsync(user, wrong));
        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Locked(), await CheckAsync(user, wrong));
        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Locked(), await CheckAsync(user, code));
    }

    [Fact]
    public async Task Code_expires_after_10_minutes()
    {
        var userA = await NewUserAsync();
        var userB = await NewUserAsync();
        await SendAsync(userA);
        await SendAsync(userB);
        var codeA = factory.Emails.LastCodeFor(userA.Email);
        var codeB = factory.Emails.LastCodeFor(userB.Email);

        factory.Clock.Advance(TimeSpan.FromMinutes(9).Add(TimeSpan.FromSeconds(59)));
        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Valid(), await CheckAsync(userA, codeA));

        factory.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Expired(), await CheckAsync(userB, codeB));
    }

    [Fact]
    public async Task Code_is_single_use()
    {
        var user = await NewUserAsync();
        await SendAsync(user);
        var code = factory.Emails.LastCodeFor(user.Email);

        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Valid(), await CheckAsync(user, code));
        Assert.Equal<OtpCheckResult>(new OtpCheckResult.Invalid(0), await CheckAsync(user, code));
    }

    [Fact]
    public async Task Failed_send_does_not_start_cooldown()
    {
        var user = await NewUserAsync();

        factory.Emails.FailNext = true;
        Assert.Equal<OtpSendResult>(new OtpSendResult.Failed(), await SendAsync(user));
        Assert.Equal<OtpSendResult>(new OtpSendResult.Sent(), await SendAsync(user));
    }

    private async Task<User> NewUserAsync()
    {
        var user = new User
        {
            Email = $"u{Guid.NewGuid():N}@test.local",
            PasswordHash = "x",
            CreatedAtUtc = factory.Clock.GetUtcNow(),
        };
        await factory.WithDbAsync(async db =>
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        });
        return user;
    }

    private async Task<OtpSendResult> SendAsync(User user)
    {
        using var scope = factory.Services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<OtpService>();
        return await svc.SendAsync(user, OtpPurpose.VerifyEmail, CancellationToken.None);
    }

    private async Task<OtpCheckResult> CheckAsync(User user, string code)
    {
        using var scope = factory.Services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<OtpService>();
        return await svc.CheckAsync(user, OtpPurpose.VerifyEmail, code);
    }

    private Task<OtpCode> RowAsync(User user) =>
        factory.WithDbAsync(db => db.OtpCodes.SingleAsync(o => o.UserId == user.Id && o.Purpose == OtpPurpose.VerifyEmail));

    private static string WrongCode(string code) =>
        code[..5] + (code[5] == '0' ? '1' : '0');
}
