using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.ApproveSubmission;

public sealed record ApproveSubmissionCommand(Guid SubmissionId, Guid SnapshotId, string? Comment);

public sealed class ApproveSubmissionHandler(
    ISubmissionRepository submissions,
    CountryAuthorization authorization,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(ApproveSubmissionCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(command.SubmissionId);
        await authorization.EnsureAssignedReviewerAsync(submission, cancellationToken);

        submission.Approve(
            command.SnapshotId,
            authorization.CurrentUserId,
            command.Comment,
            timeProvider.GetUtcNow().UtcDateTime);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
