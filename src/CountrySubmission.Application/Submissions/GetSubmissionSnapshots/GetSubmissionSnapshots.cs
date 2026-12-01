using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.GetSubmissionSnapshots;

public sealed class GetSubmissionSnapshotsHandler(ISubmissionRepository submissions, CountryAuthorization authorization)
{
    public async Task<IReadOnlyList<SnapshotResponse>> HandleAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(submissionId, cancellationToken)
            ?? throw NotFoundException.Submission(submissionId);
        await authorization.EnsureCanReadAsync(submission, cancellationToken);

        return submission.Snapshots.Select(snapshot => snapshot.ToResponse()).ToList();
    }
}
