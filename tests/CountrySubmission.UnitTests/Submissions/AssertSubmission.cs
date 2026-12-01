using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.UnitTests.Submissions;

internal static class AssertSubmission
{
    public static TException RejectedWithoutChanges<TException>(Submission submission, Action<Submission> operation)
        where TException : Exception
    {
        var before = Capture(submission);

        var exception = Assert.Throws<TException>(() => operation(submission));

        Assert.Equal(before, Capture(submission));
        return exception;
    }

    private static SubmissionState Capture(Submission submission) => new(
        submission.Status,
        submission.Version,
        submission.WorkingDocument,
        submission.AssignedReviewerId,
        submission.ApprovedSnapshotId,
        submission.Distribution,
        string.Join(',', submission.Snapshots.Select(s => $"{s.Id}:{s.Version}:{s.Document.ContentId}")),
        string.Join(',', submission.AuditEntries.Select(e => e.Id)));

    private sealed record SubmissionState(
        SubmissionStatus Status,
        int Version,
        DocumentFile? WorkingDocument,
        Guid? AssignedReviewerId,
        Guid? ApprovedSnapshotId,
        Distribution? Distribution,
        string Snapshots,
        string AuditEntries);
}
