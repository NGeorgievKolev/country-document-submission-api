using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class AuditTrailAndVersionTests
{
    [Fact]
    public void FullWorkflow_RecordsOneOrderedAuditEntryPerSuccessfulAction()
    {
        var submission = Draft();
        submission.UploadDocument(Document(1), EditorId, At(1));
        submission.AssignReviewer(ReviewerId, EditorId, At(2));
        var first = submission.SubmitForReview(EditorId, At(3));
        submission.ReturnForRevision(first.Id, ReviewerId, "Revise section 3.", At(4));
        var second = submission.SubmitForReview(EditorId, At(5));
        submission.Approve(second.Id, ReviewerId, null, At(6));
        submission.CompleteDistribution(RecipientId, EditorId, At(7));

        Assert.Equal(
            [
                (AuditAction.Created, (SubmissionStatus?)null, SubmissionStatus.Draft, (Guid?)null),
                (AuditAction.DocumentUploaded, SubmissionStatus.Draft, SubmissionStatus.Draft, null),
                (AuditAction.ReviewerAssigned, SubmissionStatus.Draft, SubmissionStatus.Draft, null),
                (AuditAction.SubmittedForReview, SubmissionStatus.Draft, SubmissionStatus.InReview, first.Id),
                (AuditAction.ReturnedForRevision, SubmissionStatus.InReview, SubmissionStatus.Returned, first.Id),
                (AuditAction.SubmittedForReview, SubmissionStatus.Returned, SubmissionStatus.InReview, second.Id),
                (AuditAction.Approved, SubmissionStatus.InReview, SubmissionStatus.Approved, second.Id),
                (AuditAction.DistributionCompleted, SubmissionStatus.Approved, SubmissionStatus.Distributed, second.Id),
            ],
            submission.AuditEntries.Select(e => (e.Action, e.FromStatus, e.ToStatus, e.SnapshotId)));

        Assert.Equal(Enumerable.Range(1, 8), submission.AuditEntries.Select(e => e.SubmissionVersion));
        Assert.Equal(Enumerable.Range(0, 8).Select(At), submission.AuditEntries.Select(e => e.OccurredAtUtc));
        Assert.All(submission.AuditEntries, e => Assert.Equal(submission.Id, e.SubmissionId));
        Assert.Equal(8, submission.Version);
    }

    [Fact]
    public void SuccessfulMutation_IncrementsVersionByOne()
    {
        var submission = Draft();
        var versions = new List<int> { submission.Version };

        submission.UploadDocument(Document(1), EditorId, At(1));
        versions.Add(submission.Version);
        submission.AssignReviewer(ReviewerId, EditorId, At(2));
        versions.Add(submission.Version);
        var snapshot = submission.SubmitForReview(EditorId, At(3));
        versions.Add(submission.Version);
        submission.Approve(snapshot.Id, ReviewerId, null, At(4));
        versions.Add(submission.Version);

        Assert.Equal([1, 2, 3, 4, 5], versions);
        Assert.Equal(submission.Version, submission.AuditEntries[^1].SubmissionVersion);
    }

    [Fact]
    public void RejectedMutation_DoesNotIncrementVersionOrRecordAudit()
    {
        var submission = InReview();
        var version = submission.Version;
        var auditCount = submission.AuditEntries.Count;

        Assert.Throws<WorkflowConflictException>(() => submission.Approve(UnknownSnapshotId, ReviewerId, null, At(4)));

        Assert.Equal(version, submission.Version);
        Assert.Equal(auditCount, submission.AuditEntries.Count);
    }
}
