using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using CountrySubmission.Application.Submissions;
using CountrySubmission.Application.Submissions.GetEligibleRecipients;
using CountrySubmission.Application.Submissions.GetEligibleReviewers;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class HttpWorkflowTests : ApiTestBase
{
    [Fact]
    public async Task CompleteWorkflow_WithRevision_PreservesSnapshotsAndDistributesApprovedVersion()
    {
        using var editor = CreateClient(NorthEditor);
        using var reviewer = CreateClient(NorthReviewer);
        var originalContent = PdfContent(1);
        var revisedContent = PdfContent(2);

        var submission = await CreateSubmissionAsync(editor);
        var submissionPath = $"/api/submissions/{submission.Id}";
        await ReadAsync<SubmissionResponse>(
            await UploadAsync(editor, submission.Id, originalContent, "framework-v1.pdf"),
            HttpStatusCode.OK);

        var reviewers = await ReadAsync<List<EligibleReviewerResponse>>(
            await editor.GetAsync($"{submissionPath}/eligible-reviewers", CancellationToken),
            HttpStatusCode.OK);
        var reviewerId = reviewers.Single(r => r.UserName == NorthReviewer).Id;
        await ReadAsync<SubmissionResponse>(
            await editor.PutAsJsonAsync($"{submissionPath}/reviewer", new { reviewerId }, CancellationToken),
            HttpStatusCode.OK);

        var firstReview = await ReadAsync<SubmissionResponse>(
            await editor.PostAsync($"{submissionPath}/submit", null, CancellationToken),
            HttpStatusCode.OK);
        var snapshotV1 = firstReview.PendingReviewSnapshotId!.Value;

        var returned = await ReadAsync<SubmissionResponse>(
            await reviewer.PostAsJsonAsync(
                $"{submissionPath}/return",
                new { snapshotId = snapshotV1, comment = "Please update the results framework." },
                CancellationToken),
            HttpStatusCode.OK);
        Assert.Equal(SubmissionStatus.Returned, returned.Status);

        await ReadAsync<SubmissionResponse>(
            await UploadAsync(editor, submission.Id, revisedContent, "framework-v2.pdf"),
            HttpStatusCode.OK);
        var secondReview = await ReadAsync<SubmissionResponse>(
            await editor.PostAsync($"{submissionPath}/submit", null, CancellationToken),
            HttpStatusCode.OK);
        var snapshotV2 = secondReview.PendingReviewSnapshotId!.Value;
        Assert.Equal(2, secondReview.LatestSnapshot!.Version);

        await ReadProblemAsync(
            await reviewer.PostAsJsonAsync($"{submissionPath}/approve", new { snapshotId = snapshotV1 }, CancellationToken),
            HttpStatusCode.Conflict);

        var approved = await ReadAsync<SubmissionResponse>(
            await reviewer.PostAsJsonAsync(
                $"{submissionPath}/approve",
                new { snapshotId = snapshotV2, comment = "Approved." },
                CancellationToken),
            HttpStatusCode.OK);
        Assert.Equal(snapshotV2, approved.ApprovedSnapshotId);

        var recipients = await ReadAsync<List<EligibleRecipientResponse>>(
            await editor.GetAsync($"{submissionPath}/eligible-recipients", CancellationToken),
            HttpStatusCode.OK);
        var recipientId = recipients.Single(r => r.Id == SeedData.NorthlandFinanceRecipientId).Id;
        var distributed = await ReadAsync<SubmissionResponse>(
            await editor.PostAsJsonAsync($"{submissionPath}/distribute", new { recipientId }, CancellationToken),
            HttpStatusCode.OK);

        var history = await ReadAsync<List<AuditEntryResponse>>(
            await reviewer.GetAsync($"{submissionPath}/history", CancellationToken),
            HttpStatusCode.OK);
        var editorId = SeedData.NorthlandEditor1Id;
        Assert.Equal(
            [
                (AuditAction.Created, editorId, (Guid?)null),
                (AuditAction.DocumentUploaded, editorId, null),
                (AuditAction.ReviewerAssigned, editorId, null),
                (AuditAction.SubmittedForReview, editorId, snapshotV1),
                (AuditAction.ReturnedForRevision, reviewerId, snapshotV1),
                (AuditAction.DocumentUploaded, editorId, null),
                (AuditAction.SubmittedForReview, editorId, snapshotV2),
                (AuditAction.Approved, reviewerId, snapshotV2),
                (AuditAction.DistributionCompleted, editorId, snapshotV2),
            ],
            history.Select(e => (e.Action, e.ActorId, e.SnapshotId)));

        var snapshots = await ReadAsync<List<SnapshotResponse>>(
            await reviewer.GetAsync($"{submissionPath}/snapshots", CancellationToken),
            HttpStatusCode.OK);
        Assert.Equal([1, 2], snapshots.Select(s => s.Version));
        AssertMetadata(snapshots[0], "framework-v1.pdf", originalContent);
        AssertMetadata(snapshots[1], "framework-v2.pdf", revisedContent);
        await AssertDownloadAsync(reviewer, submission.Id, snapshotV1, originalContent, "framework-v1.pdf");
        await AssertDownloadAsync(reviewer, submission.Id, snapshotV2, revisedContent, "framework-v2.pdf");

        Assert.Equal(SubmissionStatus.Distributed, distributed.Status);
        Assert.Equal(snapshotV2, distributed.Distribution!.SnapshotId);
        Assert.Equal(recipientId, distributed.Distribution.RecipientId);

        foreach (var operation in new[] { "upload", "assign-reviewer", "submit", "distribute" })
        {
            await ReadProblemAsync(await SendOperationAsync(editor, operation, submission.Id, snapshotV2), HttpStatusCode.Conflict);
        }

        foreach (var operation in new[] { "approve", "return" })
        {
            await ReadProblemAsync(await SendOperationAsync(reviewer, operation, submission.Id, snapshotV2), HttpStatusCode.Conflict);
        }

        Assert.Equal(distributed.Version, (await GetAsEditorAsync(submission.Id)).Version);
        Assert.Equal(2, await CountDocumentContentsAsync());
    }

    private static void AssertMetadata(SnapshotResponse snapshot, string fileName, byte[] content)
    {
        Assert.Equal(fileName, snapshot.Document.FileName);
        Assert.Equal("application/pdf", snapshot.Document.ContentType);
        Assert.Equal(content.Length, snapshot.Document.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(content)), snapshot.Document.Sha256Hash);
    }

    private static async Task AssertDownloadAsync(
        HttpClient client,
        Guid submissionId,
        Guid snapshotId,
        byte[] expectedContent,
        string expectedFileName)
    {
        var response = await client.GetAsync(
            $"/api/submissions/{submissionId}/snapshots/{snapshotId}/document",
            CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expectedContent, await response.Content.ReadAsByteArrayAsync(CancellationToken));
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(expectedFileName, response.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.CacheControl?.NoStore);
    }
}
