using Microsoft.AspNetCore.Mvc;

namespace Milemeter.Api.Common;

public static class ApiProblem
{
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
