using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.ReturnSubmissionForRevision;

public sealed record ReturnSubmissionForRevisionCommand(Guid SubmissionId, Guid SnapshotId, string Comment);

public sealed class ReturnSubmissionForRevisionHandler(
    ISubmissionRepository submissions,
    CountryAuthorization authorization,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(
        ReturnSubmissionForRevisionCommand command,
        CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(command.SubmissionId);
        await authorization.EnsureAssignedReviewerAsync(submission, cancellationToken);

        submission.ReturnForRevision(
            command.SnapshotId,
            authorization.CurrentUserId,
            command.Comment,
            timeProvider.GetUtcNow().UtcDateTime);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
