using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;
using Milemeter.Infrastructure.Email;
using Xunit;

namespace Milemeter.Api.Tests.Unit;

public class OtpEmailTests
{
    private static readonly DateTimeOffset Expiry = new(2026, 12, 3, 10, 10, 0, TimeSpan.Zero);

    [Fact]
    public void Subject_contains_the_code()
    {
        var message = OtpEmail.Build("a@test.local", "123456", OtpPurpose.VerifyEmail, Expiry);

        Assert.Contains("123456", message.Subject);
    }

    [Fact]
    public void Html_is_rtl_and_contains_the_code()
    {
        var message = OtpEmail.Build("a@test.local", "123456", OtpPurpose.VerifyEmail, Expiry);

        Assert.Contains("dir=\"rtl\"", message.Html);
        Assert.Contains("123456", message.Html);
    }

    [Fact]
    public void Text_contains_the_code()
    {
        var message = OtpEmail.Build("a@test.local", "123456", OtpPurpose.ResetPassword, Expiry);

        Assert.Contains("123456", message.Text);
    }

    [Fact]
    public void Expiry_is_shown_in_cairo_time()
    {
        // 10:10 UTC is 12:10 in Cairo in December (UTC+2).
        var message = OtpEmail.Build("a@test.local", "123456", OtpPurpose.VerifyEmail, Expiry);

        Assert.Contains("12:10", message.Html);
        Assert.Contains("12:10", message.Text);
    }

    [Fact]
    public void Recipient_is_set()
    {
        var message = OtpEmail.Build("a@test.local", "123456", OtpPurpose.VerifyEmail, Expiry);

        Assert.Equal("a@test.local", message.To);
    }

    [Fact]
    public void Verify_and_reset_have_different_subjects()
    {
        var verify = OtpEmail.Build("a@test.local", "123456", OtpPurpose.VerifyEmail, Expiry);
        var reset = OtpEmail.Build("a@test.local", "123456", OtpPurpose.ResetPassword, Expiry);

        Assert.NotEqual(verify.Subject, reset.Subject);
    }
}
