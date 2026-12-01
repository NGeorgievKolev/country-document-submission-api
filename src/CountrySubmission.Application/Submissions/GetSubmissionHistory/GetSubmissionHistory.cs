using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.GetSubmissionHistory;

public sealed class GetSubmissionHistoryHandler(ISubmissionRepository submissions, CountryAuthorization authorization)
{
    public async Task<IReadOnlyList<AuditEntryResponse>> HandleAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(submissionId, cancellationToken)
            ?? throw NotFoundException.Submission(submissionId);
        await authorization.EnsureCanReadAsync(submission, cancellationToken);

        return submission.AuditEntries.Select(entry => entry.ToResponse()).ToList();
    }
}
