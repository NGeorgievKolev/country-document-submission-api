namespace CountrySubmission.Domain.Submissions;

public sealed record Distribution
{
    internal Distribution(Guid recipientId, Guid snapshotId, Guid distributedBy, DateTime distributedAtUtc)
    {
        RecipientId = recipientId;
        SnapshotId = snapshotId;
        DistributedBy = distributedBy;
        DistributedAtUtc = distributedAtUtc;
    }

    public Guid RecipientId { get; }
    public Guid SnapshotId { get; }
    public Guid DistributedBy { get; }
    public DateTime DistributedAtUtc { get; }
}
