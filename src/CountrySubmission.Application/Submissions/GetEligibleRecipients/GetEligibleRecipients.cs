using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.GetEligibleRecipients;

public sealed record EligibleRecipientResponse(Guid Id, string Name, string Organization);

public sealed class GetEligibleRecipientsHandler(
    ISubmissionRepository submissions,
    IRecipientDirectory recipients,
    CountryAuthorization authorization)
{
    public async Task<IReadOnlyList<EligibleRecipientResponse>> HandleAsync(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(submissionId, cancellationToken)
            ?? throw NotFoundException.Submission(submissionId);
        await authorization.EnsureEditorAsync(submission, cancellationToken);

        var countryRecipients = await recipients.GetByCountryAsync(submission.CountryCode, cancellationToken);
        return countryRecipients.Select(r => new EligibleRecipientResponse(r.Id, r.Name, r.Organization)).ToList();
    }
}
