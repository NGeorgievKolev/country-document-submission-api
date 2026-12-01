using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class SubmitForReviewTests
{
    [Fact]
    public void SubmitForReview_WithoutWorkingDocument_IsRejected()
    {
        var submission = Draft();
        submission.AssignReviewer(ReviewerId, EditorId, At(1));

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.SubmitForReview(EditorId, At(2)));
    }

    [Fact]
    public void SubmitForReview_WithoutAssignedReviewer_IsRejected()
    {
        var submission = Draft();
        submission.UploadDocument(Document(1), EditorId, At(1));

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.SubmitForReview(EditorId, At(2)));
    }

    [Fact]
    public void SubmitForReview_FromDraft_CreatesSnapshotVersionOne()
    {
        var submission = ReadyForReview();

        var snapshot = submission.SubmitForReview(SecondEditorId, At(3));

        Assert.Equal(SubmissionStatus.InReview, submission.Status);
        Assert.Same(snapshot, Assert.Single(submission.Snapshots));
        Assert.Equal(1, snapshot.Version);
        Assert.Equal(submission.Id, snapshot.SubmissionId);
        Assert.Equal(Document(1), snapshot.Document);
        Assert.Equal(SecondEditorId, snapshot.SubmittedBy);
        Assert.Equal(At(3), snapshot.SubmittedAtUtc);

        var entry = submission.AuditEntries[^1];
        Assert.Equal(AuditAction.SubmittedForReview, entry.Action);
        Assert.Equal(SubmissionStatus.Draft, entry.FromStatus);
        Assert.Equal(SubmissionStatus.InReview, entry.ToStatus);
        Assert.Equal(snapshot.Id, entry.SnapshotId);
        Assert.Equal(snapshot.Document.ContentId, entry.ContentId);
        Assert.Equal(ReviewerId, entry.ReviewerId);
    }

    [Theory]
    [InlineData(SubmissionStatus.InReview)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Distributed)]
    public void SubmitForReview_OutsideDraftOrReturned_IsRejected(SubmissionStatus status)
    {
        var submission = InState(status);

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.SubmitForReview(EditorId, At(10)));
    }
}
