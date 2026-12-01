using CountrySubmission.Application.Errors;

namespace CountrySubmission.Api.Endpoints;

public sealed record CreateSubmissionRequest(string? CountryCode, string? Title);

public sealed record AssignReviewerRequest(Guid? ReviewerId);

public sealed record ApproveSubmissionRequest(Guid? SnapshotId, string? Comment);

public sealed record ReturnSubmissionRequest(Guid? SnapshotId, string? Comment);

public sealed record CompleteDistributionRequest(Guid? RecipientId);

internal static class RequestValidation
{
    public static Guid RequiredId(Guid? value, string fieldName) =>
        value is { } id && id != Guid.Empty
            ? id
            : throw new RequestValidationException($"{fieldName} is required.");
}
