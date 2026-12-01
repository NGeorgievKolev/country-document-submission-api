using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.CompleteDistribution;

public sealed record CompleteDistributionCommand(Guid SubmissionId, Guid RecipientId);

public sealed class CompleteDistributionHandler(
    ISubmissionRepository submissions,
    IRecipientDirectory recipients,
    CountryAuthorization authorization,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(CompleteDistributionCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(command.SubmissionId);
        await authorization.EnsureEditorAsync(submission, cancellationToken);

        var recipient = await recipients.FindAsync(command.RecipientId, cancellationToken);
        if (recipient is null || recipient.CountryCode != submission.CountryCode)
        {
            throw new RequestValidationException("The selected recipient is not available for the submission's country.");
        }

        submission.CompleteDistribution(recipient.Id, authorization.CurrentUserId, timeProvider.GetUtcNow().UtcDateTime);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
