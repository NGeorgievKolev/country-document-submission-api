using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.Application.Submissions;

internal static class SubmissionMapping
{
    public static SubmissionResponse ToResponse(this Submission submission)
    {
        var latestSnapshot = submission.LatestSnapshot;

        return new SubmissionResponse(
            submission.Id,
            submission.CountryCode,
            submission.Title,
            submission.Status,
            submission.CreatedBy,
            submission.CreatedAtUtc,
            submission.AssignedReviewerId,
            submission.WorkingDocument?.ToResponse(),
            latestSnapshot?.ToResponse(),
            submission.Status == SubmissionStatus.InReview ? latestSnapshot?.Id : null,
            submission.ApprovedSnapshotId,
            submission.Distribution is { } distribution
                ? new DistributionResponse(
                    distribution.RecipientId,
                    distribution.SnapshotId,
                    distribution.DistributedBy,
                    distribution.DistributedAtUtc)
                : null,
            submission.Version);
    }

    public static SnapshotResponse ToResponse(this DocumentSnapshot snapshot) => new(
        snapshot.Id,
        snapshot.Version,
        snapshot.Document.ToResponse(),
        snapshot.SubmittedBy,
        snapshot.SubmittedAtUtc);

    public static AuditEntryResponse ToResponse(this AuditEntry entry) => new(
        entry.Id,
        entry.SubmissionVersion,
        entry.Action,
        entry.ActorId,
        entry.OccurredAtUtc,
        entry.FromStatus,
        entry.ToStatus,
        entry.SnapshotId,
        entry.ReviewerId,
        entry.RecipientId,
        entry.Comment);

    private static DocumentMetadataResponse ToResponse(this DocumentFile document) =>
        new(document.FileName, document.ContentType, document.SizeBytes, document.Sha256Hash);
}
