using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;
using CountrySubmission.Domain.Exceptions;

namespace CountrySubmission.Application.Submissions.SubmitForReview;

public sealed record SubmitForReviewCommand(Guid SubmissionId);

public sealed class SubmitForReviewHandler(
    ISubmissionRepository submissions,
    CountryAuthorization authorization,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(SubmitForReviewCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(command.SubmissionId);
        await authorization.EnsureEditorAsync(submission, cancellationToken);

        if (submission.AssignedReviewerId is { } reviewerId
            && !await authorization.IsEligibleReviewerAsync(reviewerId, submission.CountryCode, cancellationToken))
        {
            throw new WorkflowConflictException(
                "The assigned reviewer is no longer a Country Reviewer for this country. Assign another reviewer first.");
        }

        submission.SubmitForReview(authorization.CurrentUserId, timeProvider.GetUtcNow().UtcDateTime);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
