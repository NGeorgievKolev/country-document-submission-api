using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.IntegrationTests.Application;

public sealed class WorkflowUseCaseTests : ApplicationTestBase
{
    [Fact]
    public async Task CompleteWorkflow_WithRevision_IsPersistedWithAuthenticatedActors()
    {
        var created = await CreateAsync(Editor);
        await UploadPdfAsync(Editor, created.Id, 1);
        await AssignAsync(Editor, created.Id, Reviewer);
        var firstReview = await SubmitAsync(Editor, created.Id);
        var returned = await ReturnAsync(Reviewer, created.Id, firstReview.PendingReviewSnapshotId!.Value);
        await UploadPdfAsync(SecondEditor, created.Id, 2);
        var secondReview = await SubmitAsync(SecondEditor, created.Id);
        var approved = await ApproveAsync(Reviewer, created.Id, secondReview.PendingReviewSnapshotId!.Value, "Approved.");
        var distributed = await DistributeAsync(Editor, created.Id, Recipient);

        Assert.Equal(SubmissionStatus.Draft, created.Status);
        Assert.Equal(SubmissionStatus.Returned, returned.Status);
        Assert.Null(returned.PendingReviewSnapshotId);
        Assert.Equal(secondReview.LatestSnapshot!.Id, approved.ApprovedSnapshotId);
        Assert.NotEqual(firstReview.LatestSnapshot!.Id, approved.ApprovedSnapshotId);
        Assert.Equal(SubmissionStatus.Distributed, distributed.Status);
        Assert.Equal(approved.ApprovedSnapshotId, distributed.Distribution!.SnapshotId);
        Assert.Equal(Recipient, distributed.Distribution.RecipientId);

        var snapshots = await SnapshotsAsync(Reviewer, created.Id);
        Assert.Equal([1, 2], snapshots.Select(s => s.Version));
        Assert.Equal(["framework-v1.pdf", "framework-v2.pdf"], snapshots.Select(s => s.Document.FileName));

        var history = await HistoryAsync(Reviewer, created.Id);
        Assert.Equal(
            [
                AuditAction.Created,
                AuditAction.DocumentUploaded,
                AuditAction.ReviewerAssigned,
                AuditAction.SubmittedForReview,
                AuditAction.ReturnedForRevision,
                AuditAction.DocumentUploaded,
                AuditAction.SubmittedForReview,
                AuditAction.Approved,
                AuditAction.DistributionCompleted,
            ],
            history.Select(e => e.Action));
        Assert.Equal(
            [Editor, Editor, Editor, Editor, Reviewer, SecondEditor, SecondEditor, Reviewer, Editor],
            history.Select(e => e.ActorId));
        Assert.Equal(Enumerable.Range(1, 9), history.Select(e => e.SubmissionVersion));
        Assert.All(history, e => Assert.Equal(DateTimeKind.Utc, e.OccurredAtUtc.Kind));
    }

    [Fact]
    public async Task Resubmission_WithoutNewUpload_CreatesNewSnapshotOfSameDocument()
    {
        var inReview = await PrepareInReviewAsync();
        await ReturnAsync(Reviewer, inReview.Id, inReview.PendingReviewSnapshotId!.Value);

        var resubmitted = await SubmitAsync(Editor, inReview.Id);

        var snapshots = await SnapshotsAsync(Editor, inReview.Id);
        Assert.Equal([1, 2], snapshots.Select(s => s.Version));
        Assert.Equal(snapshots[0].Document, snapshots[1].Document);
        Assert.Equal(snapshots[1].Id, resubmitted.PendingReviewSnapshotId);
        Assert.Equal(1, await CountDocumentContentsAsync());
    }

    [Fact]
    public async Task DownloadSnapshotDocument_ReturnsPreservedContentOfEachVersion()
    {
        var inReview = await PrepareInReviewAsync();
        await ReturnAsync(Reviewer, inReview.Id, inReview.PendingReviewSnapshotId!.Value);
        await UploadPdfAsync(Editor, inReview.Id, 2);
        var second = await SubmitAsync(Editor, inReview.Id);

        var first = await DownloadAsync(Reviewer, inReview.Id, inReview.PendingReviewSnapshotId.Value);
        var latest = await DownloadAsync(Reviewer, inReview.Id, second.PendingReviewSnapshotId!.Value);

        Assert.Equal(Content(1), first.Content);
        Assert.Equal("framework-v1.pdf", first.FileName);
        Assert.Equal(PdfContentType, first.ContentType);
        Assert.Equal(Content(2), latest.Content);
        Assert.Equal(second.LatestSnapshot!.Document.Sha256Hash, latest.Sha256Hash);
    }

    [Fact]
    public async Task ApproveStaleSnapshot_IsRejectedAsWorkflowConflictWithoutChanges()
    {
        var inReview = await PrepareInReviewAsync();
        var staleSnapshotId = inReview.PendingReviewSnapshotId!.Value;
        await ReturnAsync(Reviewer, inReview.Id, staleSnapshotId);
        var resubmitted = await SubmitAsync(Editor, inReview.Id);

        await Assert.ThrowsAsync<WorkflowConflictException>(() => ApproveAsync(Reviewer, inReview.Id, staleSnapshotId));

        var current = await GetAsync(Editor, inReview.Id);
        Assert.Equal(SubmissionStatus.InReview, current.Status);
        Assert.Equal(resubmitted.Version, current.Version);
    }
}
