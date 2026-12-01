using System.Net;
using System.Net.Http.Json;
using CountrySubmission.Application.Submissions;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class HttpAuthorizationTests : ApiTestBase
{
    private static readonly string[] s_submissionOperations =
    [
        "get", "history", "snapshots", "download", "eligible-reviewers", "eligible-recipients",
        "upload", "assign-reviewer", "submit", "approve", "return", "distribute",
    ];

    public static TheoryData<string, string> UsersWithoutAccessToNorthland()
    {
        var data = new TheoryData<string, string>();
        foreach (var user in new[] { SouthEditor, SouthReviewer, NoAccess })
        {
            foreach (var operation in s_submissionOperations)
            {
                data.Add(user, operation);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(UsersWithoutAccessToNorthland))]
    public async Task UserWithoutCountryAccess_ReceivesNotFoundForEverySubmissionEndpoint(string user, string operation)
    {
        var (submissionId, snapshotId) = await PrepareInReviewAsync();
        var before = await GetAsEditorAsync(submissionId);

        var response = await SendOperationAsync(CreateClient(user), operation, submissionId, snapshotId);

        var problem = await ReadProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal($"Submission '{submissionId}' was not found.", problem.Detail);
        Assert.Equal(before, await GetAsEditorAsync(submissionId));
    }

    [Theory]
    [InlineData("upload")]
    [InlineData("assign-reviewer")]
    [InlineData("submit")]
    [InlineData("distribute")]
    [InlineData("eligible-reviewers")]
    [InlineData("eligible-recipients")]
    public async Task AssignedReviewer_IsForbiddenFromEditorOperations(string operation)
    {
        var (submissionId, snapshotId) = await PrepareInReviewAsync();
        var before = await GetAsEditorAsync(submissionId);

        var response = await SendOperationAsync(CreateClient(NorthReviewer), operation, submissionId, snapshotId);

        await ReadProblemAsync(response, HttpStatusCode.Forbidden);
        Assert.Equal(before, await GetAsEditorAsync(submissionId));
    }

    [Theory]
    [InlineData(NorthEditor, "approve")]
    [InlineData(NorthEditor, "return")]
    [InlineData(SecondNorthEditor, "approve")]
    [InlineData(OtherNorthReviewer, "approve")]
    [InlineData(OtherNorthReviewer, "return")]
    [InlineData(DualRole, "approve")]
    public async Task UserOtherThanAssignedReviewer_IsForbiddenFromReviewDecisions(string user, string operation)
    {
        var (submissionId, snapshotId) = await PrepareInReviewAsync();
        var before = await GetAsEditorAsync(submissionId);

        var response = await SendOperationAsync(CreateClient(user), operation, submissionId, snapshotId);

        var problem = await ReadProblemAsync(response, HttpStatusCode.Forbidden);
        Assert.DoesNotContain(snapshotId.ToString(), problem.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await GetAsEditorAsync(submissionId));
    }

    [Fact]
    public async Task ClientSuppliedIdentityData_DoesNotChangeTheTrustedActor()
    {
        var (submissionId, snapshotId) = await PrepareInReviewAsync();
        using var unassigned = CreateClient(OtherNorthReviewer);
        unassigned.DefaultRequestHeaders.Add("X-User-Id", SeedData.NorthlandReviewer1Id.ToString());
        unassigned.DefaultRequestHeaders.Add("X-Role", "Reviewer");

        var spoofed = await unassigned.PostAsJsonAsync(
            $"/api/submissions/{submissionId}/approve?userId={SeedData.NorthlandReviewer1Id}",
            new { snapshotId, actorId = SeedData.NorthlandReviewer1Id, reviewerId = SeedData.NorthlandReviewer1Id, role = "Reviewer" },
            CancellationToken);
        await ReadProblemAsync(spoofed, HttpStatusCode.Forbidden);

        var approved = await CreateClient(NorthReviewer).PostAsJsonAsync(
            $"/api/submissions/{submissionId}/approve",
            new { snapshotId, actorId = SeedData.NorthlandEditor1Id },
            CancellationToken);
        await ReadAsync<SubmissionResponse>(approved, HttpStatusCode.OK);

        var history = await ReadAsync<List<AuditEntryResponse>>(
            await CreateClient(NorthEditor).GetAsync($"/api/submissions/{submissionId}/history", CancellationToken),
            HttpStatusCode.OK);
        Assert.Equal(SeedData.NorthlandReviewer1Id, history.Single(e => e.Action == AuditAction.Approved).ActorId);
    }

    [Fact]
    public async Task SnapshotOfAnotherSubmission_CannotBeDownloadedThroughAccessibleSubmission()
    {
        var (firstSubmissionId, _) = await PrepareInReviewAsync();
        var (_, otherSnapshotId) = await PrepareInReviewAsync();

        var response = await CreateClient(NorthReviewer).GetAsync(
            $"/api/submissions/{firstSubmissionId}/snapshots/{otherSnapshotId}/document",
            CancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.NotFound);
        Assert.StartsWith("Snapshot", problem.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CrossCountryReviewerAndRecipient_AreRejectedWithoutChanges()
    {
        using var editor = CreateClient(NorthEditor);
        var submission = await CreateSubmissionAsync(editor);

        var reviewer = await editor.PutAsJsonAsync(
            $"/api/submissions/{submission.Id}/reviewer",
            new { reviewerId = SeedData.SouthmereReviewerId },
            CancellationToken);
        await ReadProblemAsync(reviewer, HttpStatusCode.BadRequest);

        var (approvedId, snapshotId) = await PrepareInReviewAsync();
        await ReadAsync<SubmissionResponse>(
            await CreateClient(NorthReviewer).PostAsJsonAsync($"/api/submissions/{approvedId}/approve", new { snapshotId }, CancellationToken),
            HttpStatusCode.OK);
        var recipient = await editor.PostAsJsonAsync(
            $"/api/submissions/{approvedId}/distribute",
            new { recipientId = SeedData.SouthmereFinanceRecipientId },
            CancellationToken);
        await ReadProblemAsync(recipient, HttpStatusCode.BadRequest);

        Assert.Null((await GetAsEditorAsync(submission.Id)).AssignedReviewerId);
        var approved = await GetAsEditorAsync(approvedId);
        Assert.Equal(SubmissionStatus.Approved, approved.Status);
        Assert.Null(approved.Distribution);
    }

    [Fact]
    public async Task MultiCountryUser_RolesAreEvaluatedForTheResourceCountry()
    {
        using var dualRole = CreateClient(DualRole);
        using var editor = CreateClient(NorthEditor);
        var northland = await CreateSubmissionAsync(editor);
        await ReadAsync<SubmissionResponse>(await UploadAsync(editor, northland.Id, PdfContent(1)), HttpStatusCode.OK);
        await ReadAsync<SubmissionResponse>(
            await editor.PutAsJsonAsync(
                $"/api/submissions/{northland.Id}/reviewer",
                new { reviewerId = SeedData.DualRoleUserId },
                CancellationToken),
            HttpStatusCode.OK);
        var inReview = await ReadAsync<SubmissionResponse>(
            await editor.PostAsync($"/api/submissions/{northland.Id}/submit", null, CancellationToken),
            HttpStatusCode.OK);

        var southmere = await CreateSubmissionAsync(dualRole, SeedData.Southmere);
        var northlandCreate = await dualRole.PostAsJsonAsync(
            "/api/submissions",
            new { countryCode = SeedData.Northland, title = "Not allowed" },
            CancellationToken);
        var northlandUpload = await UploadAsync(dualRole, northland.Id, PdfContent(2));
        var approve = await dualRole.PostAsJsonAsync(
            $"/api/submissions/{northland.Id}/approve",
            new { snapshotId = inReview.PendingReviewSnapshotId },
            CancellationToken);

        Assert.Equal(SubmissionStatus.Draft, southmere.Status);
        await ReadProblemAsync(northlandCreate, HttpStatusCode.Forbidden);
        await ReadProblemAsync(northlandUpload, HttpStatusCode.Forbidden);
        Assert.Equal(SubmissionStatus.Approved, (await ReadAsync<SubmissionResponse>(approve, HttpStatusCode.OK)).Status);
    }

    [Fact]
    public async Task Listing_ReturnsOnlySubmissionsOfTheCallersCountries()
    {
        var northland = await CreateSubmissionAsync(CreateClient(NorthEditor));
        var southmere = await CreateSubmissionAsync(CreateClient(SouthEditor), SeedData.Southmere);

        async Task<Guid[]> ListAsync(string user) =>
            (await ReadAsync<SubmissionListResponse>(
                await CreateClient(user).GetAsync("/api/submissions", CancellationToken),
                HttpStatusCode.OK)).Items.Select(s => s.Id).ToArray();

        Assert.Equal([northland.Id], await ListAsync(NorthReviewer));
        Assert.Equal([southmere.Id], await ListAsync(SouthReviewer));
        Assert.Equal([southmere.Id, northland.Id], await ListAsync(DualRole));
        Assert.Empty(await ListAsync(NoAccess));
    }

    [Fact]
    public async Task UserWithoutMemberships_CannotCreateSubmissions()
    {
        var response = await CreateClient(NoAccess).PostAsJsonAsync(
            "/api/submissions",
            new { countryCode = SeedData.Northland, title = "Not allowed" },
            CancellationToken);

        await ReadProblemAsync(response, HttpStatusCode.Forbidden);
    }
}
