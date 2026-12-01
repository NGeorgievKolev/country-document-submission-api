using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.AssignReviewer;

public sealed record AssignReviewerCommand(Guid SubmissionId, Guid ReviewerId);

public sealed class AssignReviewerHandler(
    ISubmissionRepository submissions,
    CountryAuthorization authorization,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(AssignReviewerCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(command.SubmissionId);
        await authorization.EnsureEditorAsync(submission, cancellationToken);

        if (!await authorization.IsEligibleReviewerAsync(command.ReviewerId, submission.CountryCode, cancellationToken))
        {
            throw new RequestValidationException("The selected user is not a Country Reviewer for the submission's country.");
        }

        submission.AssignReviewer(command.ReviewerId, authorization.CurrentUserId, timeProvider.GetUtcNow().UtcDateTime);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
