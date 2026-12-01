using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.Application.Submissions;

public sealed record DocumentMetadataResponse(string FileName, string ContentType, long SizeBytes, string Sha256Hash);

public sealed record SnapshotResponse(
    Guid Id,
    int Version,
    DocumentMetadataResponse Document,
    Guid SubmittedBy,
    DateTime SubmittedAtUtc);

public sealed record DistributionResponse(Guid RecipientId, Guid SnapshotId, Guid DistributedBy, DateTime DistributedAtUtc);

public sealed record SubmissionResponse(
    Guid Id,
    string CountryCode,
    string Title,
    SubmissionStatus Status,
    Guid CreatedBy,
    DateTime CreatedAtUtc,
    Guid? AssignedReviewerId,
    DocumentMetadataResponse? WorkingDocument,
    SnapshotResponse? LatestSnapshot,
    Guid? PendingReviewSnapshotId,
    Guid? ApprovedSnapshotId,
    DistributionResponse? Distribution,
    int Version);

public sealed record SubmissionSummaryResponse(
    Guid Id,
    string CountryCode,
    string Title,
    SubmissionStatus Status,
    Guid? AssignedReviewerId,
    DateTime CreatedAtUtc,
    int Version);

public sealed record SubmissionListResponse(
    IReadOnlyList<SubmissionSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record AuditEntryResponse(
    Guid Id,
    int SubmissionVersion,
    AuditAction Action,
    Guid ActorId,
    DateTime OccurredAtUtc,
    SubmissionStatus? FromStatus,
    SubmissionStatus ToStatus,
    Guid? SnapshotId,
    Guid? ReviewerId,
    Guid? RecipientId,
    string? Comment);
