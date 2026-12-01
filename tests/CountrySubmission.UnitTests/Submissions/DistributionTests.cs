using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;
using static CountrySubmission.UnitTests.Submissions.TestData;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class DistributionTests
{
    public static TheoryData<string> AllOperations =>
    [
        "upload",
        "assign-reviewer",
        "submit",
        "approve",
        "return",
        "distribute",
    ];

    [Theory]
    [InlineData(SubmissionStatus.Draft)]
    [InlineData(SubmissionStatus.InReview)]
    [InlineData(SubmissionStatus.Returned)]
    public void CompleteDistribution_BeforeApproval_IsRejected(SubmissionStatus status)
    {
        var submission = InState(status);

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.CompleteDistribution(RecipientId, EditorId, At(10)));
    }

    [Fact]
    public void CompleteDistribution_AfterApproval_ReferencesApprovedSnapshot()
    {
        var submission = Approved();
        var approvedSnapshotId = submission.ApprovedSnapshotId!.Value;

        submission.CompleteDistribution(RecipientId, SecondEditorId, At(5));

        Assert.Equal(SubmissionStatus.Distributed, submission.Status);
        Assert.NotNull(submission.Distribution);
        Assert.Equal(RecipientId, submission.Distribution.RecipientId);
        Assert.Equal(approvedSnapshotId, submission.Distribution.SnapshotId);
        Assert.Equal(SecondEditorId, submission.Distribution.DistributedBy);
        Assert.Equal(At(5), submission.Distribution.DistributedAtUtc);

        var entry = submission.AuditEntries[^1];
        Assert.Equal(AuditAction.DistributionCompleted, entry.Action);
        Assert.Equal(SubmissionStatus.Approved, entry.FromStatus);
        Assert.Equal(SubmissionStatus.Distributed, entry.ToStatus);
        Assert.Equal(approvedSnapshotId, entry.SnapshotId);
        Assert.Equal(RecipientId, entry.RecipientId);
    }

    [Fact]
    public void CompleteDistribution_Twice_IsRejected()
    {
        var submission = Distributed();

        var exception = AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(
            submission, s => s.CompleteDistribution(RecipientId, EditorId, At(10)));

        Assert.Contains("already been distributed", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(AllOperations))]
    public void Mutations_AfterDistribution_AreRejected(string operation)
    {
        var submission = Distributed();
        var snapshotId = submission.LatestSnapshot!.Id;
        Action<Submission> act = operation switch
        {
            "upload" => s => s.UploadDocument(Document(2), EditorId, At(10)),
            "assign-reviewer" => s => s.AssignReviewer(OtherReviewerId, EditorId, At(10)),
            "submit" => s => s.SubmitForReview(EditorId, At(10)),
            "approve" => s => s.Approve(snapshotId, ReviewerId, null, At(10)),
            "return" => s => s.ReturnForRevision(snapshotId, ReviewerId, "Reopen.", At(10)),
            "distribute" => s => s.CompleteDistribution(RecipientId, EditorId, At(10)),
            _ => throw new ArgumentOutOfRangeException(nameof(operation)),
        };

        AssertSubmission.RejectedWithoutChanges<WorkflowConflictException>(submission, act);
    }
}
