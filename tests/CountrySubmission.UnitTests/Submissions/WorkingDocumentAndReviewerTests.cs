using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class WorkingDocumentAndReviewerTests
{
    [Fact]
    public void UploadDocument_InDraft_SetsWorkingDocumentAndRecordsAudit()
    {
        var submission = Draft();
        var document = Document(1);

        submission.UploadDocument(document, EditorId, At(1));

        Assert.Equal(document, submission.WorkingDocument);
        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        var entry = submission.AuditEntries[^1];
        Assert.Equal(AuditAction.DocumentUploaded, entry.Action);
        Assert.Equal(EditorId, entry.ActorId);
        Assert.Equal(document.ContentId, entry.ContentId);
        Assert.Equal(SubmissionStatus.Draft, entry.FromStatus);
        Assert.Equal(SubmissionStatus.Draft, entry.ToStatus);
    }

    [Fact]
    public void UploadDocument_Again_ReplacesWorkingDocument()
    {
        var submission = Draft();
        submission.UploadDocument(Document(1), EditorId, At(1));

        submission.UploadDocument(Document(2), SecondEditorId, At(2));

        Assert.Equal(Document(2), submission.WorkingDocument);
        Assert.Equal(SecondEditorId, submission.AuditEntries[^1].ActorId);
    }

    [Fact]
    public void AssignReviewer_InDraft_AssignsReviewerAndRecordsAudit()
    {
        var submission = Draft();

        submission.AssignReviewer(ReviewerId, EditorId, At(1));

        Assert.Equal(ReviewerId, submission.AssignedReviewerId);
        var entry = submission.AuditEntries[^1];
        Assert.Equal(AuditAction.ReviewerAssigned, entry.Action);
        Assert.Equal(ReviewerId, entry.ReviewerId);
    }

    [Fact]
    public void AssignReviewer_WhenReturned_ReassignsReviewer()
    {
        var submission = Returned();

        submission.AssignReviewer(OtherReviewerId, EditorId, At(10));

        Assert.Equal(OtherReviewerId, submission.AssignedReviewerId);
        Assert.Equal(SubmissionStatus.Returned, submission.Status);
    }

    [Theory]
    [InlineData(SubmissionStatus.InReview)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Distributed)]
    public void UploadDocument_OutsideDraftOrReturned_IsRejected(SubmissionStatus status)
    {
        var submission = InState(status);

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.UploadDocument(Document(2), EditorId, At(10)));
    }

    [Theory]
    [InlineData(SubmissionStatus.InReview)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Distributed)]
    public void AssignReviewer_OutsideDraftOrReturned_IsRejected(SubmissionStatus status)
    {
        var submission = InState(status);

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.AssignReviewer(OtherReviewerId, EditorId, At(10)));
    }
}
