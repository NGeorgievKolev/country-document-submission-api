namespace CountrySubmission.Application.Errors;

public sealed class AuthenticationRequiredException()
    : Exception("Authentication is required.");

public sealed class NotFoundException(string resource, Guid id)
    : Exception($"{resource} '{id}' was not found.")
{
    public static NotFoundException Submission(Guid id) => new("Submission", id);

    public static NotFoundException Snapshot(Guid id) => new("Snapshot", id);
}

public sealed class ForbiddenException(string message) : Exception(message);

public sealed class RequestValidationException(string message) : Exception(message);
