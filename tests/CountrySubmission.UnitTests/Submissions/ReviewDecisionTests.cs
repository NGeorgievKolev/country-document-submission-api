using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class ReviewDecisionTests
{
    [Fact]
    public void Approve_ByAssignedReviewer_ApprovesPendingSnapshot()
    {
        var submission = InReview();
        var snapshotId = submission.LatestSnapshot!.Id;

        submission.Approve(snapshotId, ReviewerId, "  Looks good.  ", At(4));

        Assert.Equal(SubmissionStatus.Approved, submission.Status);
        Assert.Equal(snapshotId, submission.ApprovedSnapshotId);
        var entry = submission.AuditEntries[^1];
        Assert.Equal(AuditAction.Approved, entry.Action);
        Assert.Equal(ReviewerId, entry.ActorId);
        Assert.Equal(SubmissionStatus.InReview, entry.FromStatus);
        Assert.Equal(SubmissionStatus.Approved, entry.ToStatus);
        Assert.Equal(snapshotId, entry.SnapshotId);
        Assert.Equal("Looks good.", entry.Comment);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Approve_WithoutComment_IsAllowed(string? comment)
    {
        var submission = InReview();

        submission.Approve(submission.LatestSnapshot!.Id, ReviewerId, comment, At(4));

        Assert.Equal(SubmissionStatus.Approved, submission.Status);
        Assert.Null(submission.AuditEntries[^1].Comment);
    }

    [Fact]
    public void ReturnForRevision_ByAssignedReviewer_ReturnsWithComment()
    {
        var submission = InReview();
        var snapshotId = submission.LatestSnapshot!.Id;

        submission.ReturnForRevision(snapshotId, ReviewerId, "Update the results framework.", At(4));

        Assert.Equal(SubmissionStatus.Returned, submission.Status);
        Assert.Null(submission.ApprovedSnapshotId);
        Assert.Equal(ReviewerId, submission.AssignedReviewerId);
        var entry = submission.AuditEntries[^1];
        Assert.Equal(AuditAction.ReturnedForRevision, entry.Action);
        Assert.Equal(SubmissionStatus.InReview, entry.FromStatus);
        Assert.Equal(SubmissionStatus.Returned, entry.ToStatus);
        Assert.Equal(snapshotId, entry.SnapshotId);
        Assert.Equal("Update the results framework.", entry.Comment);
    }

    [Fact]
    public void Approve_ByUnassignedReviewer_IsRejected()
    {
        var submission = InReview();

        AssertSubmission.RejectedWithoutChanges<ReviewerNotAssignedException>(
            submission, s => s.Approve(s.LatestSnapshot!.Id, OtherReviewerId, null, At(4)));
    }

    [Fact]
    public void ReturnForRevision_ByUnassignedReviewer_IsRejected()
    {
        var submission = InReview();

        AssertSubmission.RejectedWithoutChanges<ReviewerNotAssignedException>(
            submission, s => s.ReturnForRevision(s.LatestSnapshot!.Id, OtherReviewerId, "Needs work.", At(4)));
    }

    [Fact]
    public void Approve_ByPreviouslyAssignedReviewer_IsRejectedAfterReassignment()
    {
        var submission = Returned();
        submission.AssignReviewer(OtherReviewerId, EditorId, At(5));
        submission.SubmitForReview(EditorId, At(6));

        AssertSubmission.RejectedWithoutChanges<ReviewerNotAssignedException>(
            submission, s => s.Approve(s.LatestSnapshot!.Id, ReviewerId, null, At(7)));
    }

    [Fact]
    public void Approve_WithStaleSnapshot_IsRejected()
    {
        var submission = Returned();
        var staleSnapshotId = submission.LatestSnapshot!.Id;
        submission.SubmitForReview(EditorId, At(5));

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.Approve(staleSnapshotId, ReviewerId, null, At(6)));
    }

    [Fact]
    public void ReturnForRevision_WithStaleSnapshot_IsRejected()
    {
        var submission = Returned();
        var staleSnapshotId = submission.LatestSnapshot!.Id;
        submission.SubmitForReview(EditorId, At(5));

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.ReturnForRevision(staleSnapshotId, ReviewerId, "Still incomplete.", At(6)));
    }

    [Fact]
    public void Approve_WithUnknownSnapshot_IsRejected()
    {
        var submission = InReview();

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.Approve(UnknownSnapshotId, ReviewerId, null, At(4)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ReturnForRevision_WithoutMeaningfulComment_IsRejected(string comment)
    {
        var submission = InReview();

        AssertSubmission.RejectedWithoutChanges<DomainValidationException>(
            submission, s => s.ReturnForRevision(s.LatestSnapshot!.Id, ReviewerId, comment, At(4)));
    }

    [Fact]
    public void ReturnForRevision_WithTooLongComment_IsRejected()
    {
        var submission = InReview();
        var comment = new string('x', Submission.MaxCommentLength + 1);

        AssertSubmission.RejectedWithoutChanges<DomainValidationException>(
            submission, s => s.ReturnForRevision(s.LatestSnapshot!.Id, ReviewerId, comment, At(4)));
    }

    [Theory]
    [InlineData(SubmissionStatus.Draft)]
    [InlineData(SubmissionStatus.Returned)]
    [InlineData(SubmissionStatus.Approved)]
    [InlineData(SubmissionStatus.Distributed)]
    public void ReviewDecisions_OutsideInReview_AreRejected(SubmissionStatus status)
    {
        var submission = InState(status);
        var snapshotId = submission.LatestSnapshot?.Id ?? UnknownSnapshotId;

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.Approve(snapshotId, ReviewerId, null, At(10)));
        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.ReturnForRevision(snapshotId, ReviewerId, "Needs work.", At(10)));
    }
}
