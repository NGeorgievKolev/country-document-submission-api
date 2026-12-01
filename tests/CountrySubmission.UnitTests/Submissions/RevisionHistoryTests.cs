using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class RevisionHistoryTests
{
    [Fact]
    public void Resubmit_AfterRevision_CreatesVersionTwoAndPreservesVersionOne()
    {
        var submission = Returned();
        var first = submission.LatestSnapshot!;
        var firstDocument = first.Document;

        submission.UploadDocument(Document(2, "partnership-framework-rev2.pdf"), EditorId, At(5));
        var second = submission.SubmitForReview(EditorId, At(6));

        Assert.Equal(SubmissionStatus.InReview, submission.Status);
        Assert.Equal([1, 2], submission.Snapshots.Select(s => s.Version));
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(Document(2, "partnership-framework-rev2.pdf"), second.Document);
        Assert.Same(first, submission.Snapshots[0]);
        Assert.Equal(firstDocument, first.Document);
        Assert.Equal(Document(1), first.Document);
        Assert.Equal(At(3), first.SubmittedAtUtc);
    }

    [Fact]
    public void Resubmit_WithoutNewUpload_CreatesDistinctSnapshotOfSameContent()
    {
        var submission = Returned();
        var first = submission.LatestSnapshot!;

        var second = submission.SubmitForReview(SecondEditorId, At(5));

        Assert.Equal(2, second.Version);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(first.Document.ContentId, second.Document.ContentId);
        Assert.Equal(SecondEditorId, second.SubmittedBy);
        Assert.Equal(EditorId, first.SubmittedBy);
        Assert.Equal(At(3), first.SubmittedAtUtc);
    }

    [Fact]
    public void UploadDocument_AfterReturn_DoesNotChangeSubmittedSnapshot()
    {
        var submission = Returned();
        var snapshot = submission.LatestSnapshot!;

        submission.UploadDocument(Document(2, "revised.pdf"), EditorId, At(5));

        Assert.Equal(Document(1), snapshot.Document);
        Assert.Equal(Document(2, "revised.pdf"), submission.WorkingDocument);
        Assert.Single(submission.Snapshots);
    }

    [Fact]
    public void Approve_AfterResubmission_ReferencesLatestSnapshotOnly()
    {
        var submission = Returned();
        var first = submission.LatestSnapshot!;
        submission.UploadDocument(Document(2), EditorId, At(5));
        var second = submission.SubmitForReview(EditorId, At(6));

        submission.Approve(second.Id, ReviewerId, null, At(7));

        Assert.Equal(second.Id, submission.ApprovedSnapshotId);
        Assert.NotEqual(first.Id, submission.ApprovedSnapshotId);
        Assert.Equal(second.Id, submission.AuditEntries[^1].SnapshotId);
    }

    [Fact]
    public void HistoricalCollections_CannotBeModifiedByConsumers()
    {
        var submission = InReview();

        Assert.Throws<NotSupportedException>(() => ((ICollection<DocumentSnapshot>)submission.Snapshots).Clear());
        Assert.Throws<NotSupportedException>(() => ((ICollection<AuditEntry>)submission.AuditEntries).Clear());
        Assert.Single(submission.Snapshots);
    }
}
