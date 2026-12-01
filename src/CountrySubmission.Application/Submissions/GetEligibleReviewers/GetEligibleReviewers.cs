using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;
using CountrySubmission.Domain.Identity;

namespace CountrySubmission.Application.Submissions.GetEligibleReviewers;

public sealed record EligibleReviewerResponse(Guid Id, string UserName, string DisplayName);

public sealed class GetEligibleReviewersHandler(
    ISubmissionRepository submissions,
    IUserDirectory users,
    CountryAuthorization authorization)
{
    public async Task<IReadOnlyList<EligibleReviewerResponse>> HandleAsync(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(submissionId, cancellationToken)
            ?? throw NotFoundException.Submission(submissionId);
        await authorization.EnsureEditorAsync(submission, cancellationToken);

        var reviewers = await users.GetUsersInRoleAsync(submission.CountryCode, CountryRole.Reviewer, cancellationToken);
        return reviewers.Select(u => new EligibleReviewerResponse(u.Id, u.UserName, u.DisplayName)).ToList();
    }
}
