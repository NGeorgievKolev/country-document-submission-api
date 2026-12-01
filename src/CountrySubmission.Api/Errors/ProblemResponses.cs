using System.Diagnostics;
using System.Text.Json;
using CountrySubmission.Api.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace CountrySubmission.Api.Errors;

internal static class ProblemResponses
{
    public static Task WriteAsync(HttpContext httpContext, int status, string title, string? detail)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = status;
        return httpContext.Response.WriteAsJsonAsync(
            problem,
            options: (JsonSerializerOptions?)null,
            contentType: "application/problem+json",
            cancellationToken: httpContext.RequestAborted);
    }

    public static Task WriteStatusCodeAsync(StatusCodeContext context)
    {
        var status = context.HttpContext.Response.StatusCode;
        var detail = status == StatusCodes.Status401Unauthorized
            ? $"Provide the user name of a seeded development user in the {DevelopmentAuthenticationHandler.HeaderName} header."
            : null;

        return WriteAsync(context.HttpContext, status, ReasonPhrases.GetReasonPhrase(status), detail);
    }
}
