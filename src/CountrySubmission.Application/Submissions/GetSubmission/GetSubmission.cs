using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.GetSubmission;

public sealed class GetSubmissionHandler(ISubmissionRepository submissions, CountryAuthorization authorization)
{
    public async Task<SubmissionResponse> HandleAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(submissionId, cancellationToken)
            ?? throw NotFoundException.Submission(submissionId);
        await authorization.EnsureCanReadAsync(submission, cancellationToken);

        return submission.ToResponse();
    }
}
