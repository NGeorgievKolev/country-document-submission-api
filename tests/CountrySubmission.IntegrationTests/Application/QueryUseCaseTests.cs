using CountrySubmission.Application.Errors;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Infrastructure.Persistence;

namespace CountrySubmission.IntegrationTests.Application;

public sealed class QueryUseCaseTests : ApplicationTestBase
{
    [Fact]
    public async Task ListSubmissions_ReturnsOnlySubmissionsOfTheUsersCountries()
    {
        var firstNorthland = await CreateAsync(Editor);
        var secondNorthland = await CreateAsync(SecondEditor);
        var southmere = await CreateAsync(SouthEditor, SeedData.Southmere);

        var northlandEditorView = await ListAsync(Editor);
        var northlandReviewerView = await ListAsync(Reviewer);
        var southmereView = await ListAsync(SouthReviewer);
        var dualRoleView = await ListAsync(DualRoleUser);

        Assert.Equal([secondNorthland.Id, firstNorthland.Id], northlandEditorView.Items.Select(s => s.Id));
        Assert.Equal(northlandEditorView.Items, northlandReviewerView.Items);
        Assert.Equal([southmere.Id], southmereView.Items.Select(s => s.Id));
        Assert.Equal(3, dualRoleView.TotalCount);
        Assert.All(northlandEditorView.Items, s => Assert.Equal(SeedData.Northland, s.CountryCode));
    }

    [Fact]
    public async Task ListSubmissions_UsesBoundedPagination()
    {
        await CreateAsync(Editor);
        await CreateAsync(Editor);
        var oldestFirstPageWouldMiss = await CreateAsync(SouthEditor, SeedData.Southmere);

        var page = await ListAsync(DualRoleUser, page: 2, pageSize: 2);

        Assert.Single(page.Items);
        Assert.Equal(3, page.TotalCount);
        Assert.DoesNotContain(page.Items, s => s.Id == oldestFirstPageWouldMiss.Id);
        await Assert.ThrowsAsync<RequestValidationException>(() => ListAsync(Editor, pageSize: 101));
        await Assert.ThrowsAsync<RequestValidationException>(() => ListAsync(Editor, page: 0));
        await Assert.ThrowsAsync<RequestValidationException>(() => ListAsync(Editor, page: int.MaxValue, pageSize: 100));
    }

    [Fact]
    public async Task DownloadSnapshotDocument_RejectsSnapshotOfAnotherSubmission()
    {
        var first = await PrepareInReviewAsync();
        var second = await PrepareInReviewAsync();

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => DownloadAsync(Reviewer, first.Id, second.PendingReviewSnapshotId!.Value));

        Assert.StartsWith("Snapshot", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EligibleReviewersAndRecipients_AreScopedToTheSubmissionCountry()
    {
        var submission = await CreateAsync(Editor);

        var reviewers = await EligibleReviewersAsync(Editor, submission.Id);
        var recipients = await EligibleRecipientsAsync(SecondEditor, submission.Id);

        Assert.Equal(
            [SeedData.DualRoleUserId, SeedData.NorthlandReviewer1Id, SeedData.NorthlandReviewer2Id],
            reviewers.Select(r => r.Id));
        Assert.Equal(
            [SeedData.NorthlandFinanceRecipientId, SeedData.NorthlandPlanningRecipientId],
            recipients.Select(r => r.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => EligibleRecipientsAsync(Reviewer, submission.Id));
    }

    [Fact]
    public async Task CurrentUser_ReturnsServerSideMembershipsPerCountry()
    {
        var profile = await CurrentUserAsync(DualRoleUser);

        Assert.Equal("dual.role", profile.UserName);
        Assert.Equal(
            [(SeedData.Northland, CountryRole.Reviewer), (SeedData.Southmere, CountryRole.Editor)],
            profile.Memberships.Select(m => (m.CountryCode, m.Role)));
    }
}
