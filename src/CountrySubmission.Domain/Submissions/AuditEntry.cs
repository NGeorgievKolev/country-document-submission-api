namespace CountrySubmission.Domain.Submissions;

public sealed class AuditEntry
{
    internal AuditEntry(
        Guid submissionId,
        int submissionVersion,
        AuditAction action,
        Guid actorId,
        DateTime occurredAtUtc,
        SubmissionStatus? fromStatus,
        SubmissionStatus toStatus,
        Guid? snapshotId,
        Guid? contentId,
        Guid? reviewerId,
        Guid? recipientId,
        string? comment)
    {
        Id = Guid.CreateVersion7(occurredAtUtc);
        SubmissionId = submissionId;
        SubmissionVersion = submissionVersion;
        Action = action;
        ActorId = actorId;
        OccurredAtUtc = occurredAtUtc;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        SnapshotId = snapshotId;
        ContentId = contentId;
        ReviewerId = reviewerId;
        RecipientId = recipientId;
        Comment = comment;
    }

    public Guid Id { get; private set; }
    public Guid SubmissionId { get; private set; }
    public int SubmissionVersion { get; private set; }
    public AuditAction Action { get; private set; }
    public Guid ActorId { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
    public SubmissionStatus? FromStatus { get; private set; }
    public SubmissionStatus ToStatus { get; private set; }
    public Guid? SnapshotId { get; private set; }
    public Guid? ContentId { get; private set; }
    public Guid? ReviewerId { get; private set; }
    public Guid? RecipientId { get; private set; }
    public string? Comment { get; private set; }
}
