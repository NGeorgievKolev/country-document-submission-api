using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.WebUtilities;

namespace CountrySubmission.Api.Errors;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            AuthenticationRequiredException => (StatusCodes.Status401Unauthorized, "Authentication required", exception.Message),
            ForbiddenException or ReviewerNotAssignedException => (StatusCodes.Status403Forbidden, "Forbidden", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found", exception.Message),
            RequestValidationException or DomainValidationException => (StatusCodes.Status400BadRequest, "Invalid request", exception.Message),
            WorkflowConflictException => (StatusCodes.Status409Conflict, "Workflow conflict", exception.Message),
            ConcurrencyConflictException => (StatusCodes.Status409Conflict, "Concurrency conflict", exception.Message),
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } =>
                (StatusCodes.Status413PayloadTooLarge, "Payload too large", "The request body exceeds the allowed size."),
            BadHttpRequestException badRequest =>
                (badRequest.StatusCode, ReasonPhrases.GetReasonPhrase(badRequest.StatusCode), "The request could not be read."),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error", "An unexpected error occurred."),
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation(
                "Request {Method} {Path} rejected with {StatusCode}: {ExceptionType}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                status,
                exception.GetType().Name);
        }

        await ProblemResponses.WriteAsync(httpContext, status, title, detail);
        return true;
    }
}
