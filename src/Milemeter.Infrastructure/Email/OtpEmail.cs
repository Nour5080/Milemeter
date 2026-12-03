using System.Globalization;
using Milemeter.Domain.Entities;
using Milemeter.Domain.Enums;

namespace Milemeter.Infrastructure.Email;

public static class OtpEmail
{
    private static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static EmailMessage Build(string to, string code, OtpPurpose purpose, DateTimeOffset expiresAtUtc)
    {
        var (subject, intro) = purpose switch
        {
            OtpPurpose.VerifyEmail => (
                $"رمز تأكيد Milemeter: {code}",
                "رمز تأكيد بريدك الإلكتروني هو:"),
            OtpPurpose.ResetPassword => (
                $"رمز إعادة تعيين كلمة السر في Milemeter: {code}",
                "رمز إعادة تعيين كلمة السر هو:"),
            _ => throw new ArgumentOutOfRangeException(nameof(purpose)),
        };

        var time = TimeZoneInfo.ConvertTime(expiresAtUtc, Cairo).ToString("HH:mm", CultureInfo.InvariantCulture);
        var expiryLine = $"الرمز صالح حتى الساعة {time} بتوقيت القاهرة (10 دقائق).";
        const string footer = "إذا لم تطلب هذا الرمز، تجاهل هذه الرسالة.";

        var html =
            "<div dir=\"rtl\" style=\"font-family:Tahoma,Arial,sans-serif\">" +
            $"<p>{intro}</p>" +
            $"<p style=\"font-size:28px;font-weight:bold;letter-spacing:6px\">{code}</p>" +
            $"<p>{expiryLine}</p>" +
            $"<p>{footer}</p>" +
            "</div>";

        var text = string.Join(Environment.NewLine, intro, code, expiryLine, footer);

        return new EmailMessage(to, subject, html, text);
    }
}
