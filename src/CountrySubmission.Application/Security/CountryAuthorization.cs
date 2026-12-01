using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.Application.Security;

public sealed class CountryAuthorization(ICurrentUser currentUser, IUserDirectory userDirectory)
{
    private IReadOnlyList<CountryMembership>? _memberships;

    public Guid CurrentUserId => currentUser.UserId ?? throw new AuthenticationRequiredException();

    public async Task<IReadOnlyList<CountryMembership>> GetMembershipsAsync(CancellationToken cancellationToken) =>
        _memberships ??= await userDirectory.GetMembershipsAsync(CurrentUserId, cancellationToken);

    public async Task EnsureCanCreateInAsync(string countryCode, CancellationToken cancellationToken)
    {
        if (await FindRoleAsync(countryCode, cancellationToken) != CountryRole.Editor)
        {
            throw new ForbiddenException($"Only a Country Editor of {countryCode} can create submissions.");
        }
    }

    public Task EnsureCanReadAsync(Submission submission, CancellationToken cancellationToken) =>
        GetRoleForSubmissionAsync(submission, cancellationToken);

    public async Task EnsureEditorAsync(Submission submission, CancellationToken cancellationToken)
    {
        if (await GetRoleForSubmissionAsync(submission, cancellationToken) != CountryRole.Editor)
        {
            throw new ForbiddenException("Only a Country Editor of the submission's country can perform this operation.");
        }
    }

    public async Task EnsureAssignedReviewerAsync(Submission submission, CancellationToken cancellationToken)
    {
        var role = await GetRoleForSubmissionAsync(submission, cancellationToken);
        if (role != CountryRole.Reviewer || submission.AssignedReviewerId != CurrentUserId)
        {
            throw new ForbiddenException("Only the Country Reviewer assigned to this submission can make a review decision.");
        }
    }

    public async Task<bool> IsEligibleReviewerAsync(Guid userId, string countryCode, CancellationToken cancellationToken)
    {
        var memberships = await userDirectory.GetMembershipsAsync(userId, cancellationToken);
        return memberships.Any(m => m.CountryCode == countryCode && m.Role == CountryRole.Reviewer);
    }

    private async Task<CountryRole> GetRoleForSubmissionAsync(Submission submission, CancellationToken cancellationToken) =>
        await FindRoleAsync(submission.CountryCode, cancellationToken)
        ?? throw NotFoundException.Submission(submission.Id);

    private async Task<CountryRole?> FindRoleAsync(string countryCode, CancellationToken cancellationToken)
    {
        var memberships = await GetMembershipsAsync(cancellationToken);
        return memberships.SingleOrDefault(m => m.CountryCode == countryCode)?.Role;
    }
}
