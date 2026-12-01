using CountrySubmission.Application.Errors;
using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;

namespace CountrySubmission.IntegrationTests.Application;

public sealed class AuthorizationTests : ApplicationTestBase
{
    public static TheoryData<Guid> IneligibleReviewers =>
    [
        SeedData.NorthlandEditor2Id,
        SeedData.SouthmereReviewerId,
        SeedData.NoAccessUserId,
        Guid.Parse("dddddddd-0000-0000-0000-000000000001"),
    ];

    [Fact]
    public async Task Reviewer_CannotPerformEditorOperations()
    {
        var draftId = await PrepareDraftAsync();
        var approved = await PrepareApprovedAsync();
        var draftVersion = (await GetAsync(Editor, draftId)).Version;

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateAsync(Reviewer));
        await Assert.ThrowsAsync<ForbiddenException>(() => UploadPdfAsync(Reviewer, draftId, 2));
        await Assert.ThrowsAsync<ForbiddenException>(() => AssignAsync(Reviewer, draftId, OtherReviewer));
        await Assert.ThrowsAsync<ForbiddenException>(() => SubmitAsync(Reviewer, draftId));
        await Assert.ThrowsAsync<ForbiddenException>(() => EligibleReviewersAsync(Reviewer, draftId));
        await Assert.ThrowsAsync<ForbiddenException>(() => DistributeAsync(Reviewer, approved.Id, Recipient));

        Assert.Equal(draftVersion, (await GetAsync(Editor, draftId)).Version);
        Assert.Equal(SubmissionStatus.Approved, (await GetAsync(Editor, approved.Id)).Status);
    }

    [Fact]
    public async Task Editor_CannotApproveOrReturn()
    {
        var inReview = await PrepareInReviewAsync();
        var snapshotId = inReview.PendingReviewSnapshotId!.Value;

        await Assert.ThrowsAsync<ForbiddenException>(() => ApproveAsync(Editor, inReview.Id, snapshotId));
        await Assert.ThrowsAsync<ForbiddenException>(() => ReturnAsync(SecondEditor, inReview.Id, snapshotId));

        Assert.Equal(SubmissionStatus.InReview, (await GetAsync(Editor, inReview.Id)).Status);
    }

    [Fact]
    public async Task UnassignedReviewer_IsForbiddenWithoutLearningWorkflowState()
    {
        var inReview = await PrepareInReviewAsync();
        var snapshotId = inReview.PendingReviewSnapshotId!.Value;

        var approve = await Assert.ThrowsAsync<ForbiddenException>(() => ApproveAsync(OtherReviewer, inReview.Id, Guid.Empty));
        var returnForRevision = await Assert.ThrowsAsync<ForbiddenException>(
            () => ReturnAsync(OtherReviewer, inReview.Id, snapshotId));

        Assert.Equal(approve.Message, returnForRevision.Message);
        Assert.DoesNotContain(snapshotId.ToString(), approve.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(nameof(SubmissionStatus.InReview), approve.Message, StringComparison.Ordinal);
        Assert.Equal(inReview.Version, (await GetAsync(Editor, inReview.Id)).Version);
    }

    [Fact]
    public async Task CrossCountryUsers_ReceiveTheSameNotFoundAsForMissingSubmissions()
    {
        var inReview = await PrepareInReviewAsync();
        var snapshotId = inReview.PendingReviewSnapshotId!.Value;
        var missingId = Guid.Parse("dddddddd-0000-0000-0000-000000000002");
        var expectedMessage = NotFoundException.Submission(inReview.Id).Message;

        foreach (var user in new[] { SouthEditor, SouthReviewer })
        {
            Assert.Equal(expectedMessage, (await Assert.ThrowsAsync<NotFoundException>(() => GetAsync(user, inReview.Id))).Message);
            await Assert.ThrowsAsync<NotFoundException>(() => HistoryAsync(user, inReview.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => SnapshotsAsync(user, inReview.Id));
            await Assert.ThrowsAsync<NotFoundException>(() => DownloadAsync(user, inReview.Id, snapshotId));
            await Assert.ThrowsAsync<NotFoundException>(() => UploadPdfAsync(user, inReview.Id, 2));
            await Assert.ThrowsAsync<NotFoundException>(() => ApproveAsync(user, inReview.Id, snapshotId));
            await Assert.ThrowsAsync<NotFoundException>(() => EligibleRecipientsAsync(user, inReview.Id));
        }

        Assert.Equal(
            NotFoundException.Submission(missingId).Message,
            (await Assert.ThrowsAsync<NotFoundException>(() => GetAsync(SouthEditor, missingId))).Message);
        Assert.Equal(inReview.Version, (await GetAsync(Editor, inReview.Id)).Version);
    }

    [Fact]
    public async Task UserWithoutMemberships_CannotAccessCountryScopedData()
    {
        var submissionId = await PrepareDraftAsync();

        Assert.Empty((await ListAsync(NoAccessUser)).Items);
        await Assert.ThrowsAsync<NotFoundException>(() => GetAsync(NoAccessUser, submissionId));
        await Assert.ThrowsAsync<NotFoundException>(() => HistoryAsync(NoAccessUser, submissionId));
        await Assert.ThrowsAsync<ForbiddenException>(() => CreateAsync(NoAccessUser));
        Assert.Empty((await CurrentUserAsync(NoAccessUser)).Memberships);
    }

    [Fact]
    public async Task UnauthenticatedRequests_AreRejected()
    {
        var submissionId = await PrepareDraftAsync();

        await Assert.ThrowsAsync<AuthenticationRequiredException>(() => GetAsync(null, submissionId));
        await Assert.ThrowsAsync<AuthenticationRequiredException>(() => ListAsync(null));
        await Assert.ThrowsAsync<AuthenticationRequiredException>(() => CreateAsync(null));
    }

    [Theory]
    [MemberData(nameof(IneligibleReviewers))]
    public async Task AssignReviewer_RejectsUsersWhoAreNotReviewersOfTheCountry(Guid candidateId)
    {
        var submission = await CreateAsync(Editor);

        await Assert.ThrowsAsync<RequestValidationException>(() => AssignAsync(Editor, submission.Id, candidateId));

        Assert.Null((await GetAsync(Editor, submission.Id)).AssignedReviewerId);
    }

    [Fact]
    public async Task MultiCountryUser_HasIndependentRolesPerCountry()
    {
        var northland = await CreateAsync(Editor);
        await UploadPdfAsync(Editor, northland.Id);
        await AssignAsync(Editor, northland.Id, DualRoleUser);
        var northlandReview = await SubmitAsync(Editor, northland.Id);
        var southmere = await CreateAsync(DualRoleUser, SeedData.Southmere);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateAsync(DualRoleUser, SeedData.Northland));
        await Assert.ThrowsAsync<ForbiddenException>(() => UploadPdfAsync(DualRoleUser, northland.Id, 2));
        await Assert.ThrowsAsync<RequestValidationException>(() => AssignAsync(DualRoleUser, southmere.Id, DualRoleUser));
        var approved = await ApproveAsync(DualRoleUser, northland.Id, northlandReview.PendingReviewSnapshotId!.Value);

        Assert.Equal(SubmissionStatus.Approved, approved.Status);
        Assert.Equal(SeedData.Southmere, southmere.CountryCode);
        Assert.Equal(DualRoleUser, southmere.CreatedBy);
    }

    [Fact]
    public async Task ReviewerEligibility_IsCheckedAgainWhenSubmitting()
    {
        var submissionId = await PrepareDraftAsync();
        await RemoveMembershipAsync(Reviewer, SeedData.Northland);

        await Assert.ThrowsAsync<WorkflowConflictException>(() => SubmitAsync(Editor, submissionId));

        var submission = await GetAsync(Editor, submissionId);
        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        Assert.Null(submission.LatestSnapshot);
    }

    [Fact]
    public async Task ReviewerEligibility_IsCheckedAgainWhenDeciding()
    {
        var inReview = await PrepareInReviewAsync();
        var snapshotId = inReview.PendingReviewSnapshotId!.Value;

        await ChangeRoleAsync(Reviewer, SeedData.Northland, CountryRole.Editor);
        await Assert.ThrowsAsync<ForbiddenException>(() => ApproveAsync(Reviewer, inReview.Id, snapshotId));

        await RemoveMembershipAsync(Reviewer, SeedData.Northland);
        await Assert.ThrowsAsync<NotFoundException>(() => ReturnAsync(Reviewer, inReview.Id, snapshotId));

        Assert.Equal(SubmissionStatus.InReview, (await GetAsync(Editor, inReview.Id)).Status);
    }

    [Fact]
    public async Task CompleteDistribution_RejectsRecipientsOutsideTheSubmissionCountry()
    {
        var approved = await PrepareApprovedAsync();

        await Assert.ThrowsAsync<RequestValidationException>(
            () => DistributeAsync(Editor, approved.Id, SeedData.SouthmereFinanceRecipientId));
        await Assert.ThrowsAsync<RequestValidationException>(
            () => DistributeAsync(Editor, approved.Id, Guid.Parse("dddddddd-0000-0000-0000-000000000003")));

        var submission = await GetAsync(Editor, approved.Id);
        Assert.Equal(SubmissionStatus.Approved, submission.Status);
        Assert.Null(submission.Distribution);
    }
}
