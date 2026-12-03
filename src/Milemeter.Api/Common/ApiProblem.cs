using Microsoft.AspNetCore.Mvc;
using Milemeter.Application.Auth;

namespace Milemeter.Api.Common;

public static class ApiProblem
{
    public static IActionResult ForOtp(OtpCheckResult result) => result switch
    {
        OtpCheckResult.Invalid invalid => Create(400, "otp_invalid", "The code is incorrect.",
            new Dictionary<string, object?> { ["triesLeft"] = invalid.TriesLeft }),
        OtpCheckResult.Expired => Create(400, "otp_expired", "The code has expired. Request a new one."),
        OtpCheckResult.Locked => Create(400, "otp_locked", "Too many wrong attempts. Request a new code."),
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };

    public static ObjectResult Create(int status, string code, string title, IDictionary<string, object?>? extra = null)
    {
        var problemDetails = new ProblemDetails { Status = status, Title = title };
        problemDetails.Extensions["code"] = code;

        if (extra is not null)
        {
            foreach (var (key, value) in extra)
                problemDetails.Extensions[key] = value;
        }

        return new ObjectResult(problemDetails)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" },
        };
    }
}
