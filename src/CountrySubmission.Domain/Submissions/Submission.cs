using CountrySubmission.Domain.Countries;
using CountrySubmission.Domain.Exceptions;

namespace CountrySubmission.Domain.Submissions;

public sealed class Submission
{
    public const int MaxTitleLength = 200;
    public const int MaxCommentLength = 2000;

    private readonly List<DocumentSnapshot> _snapshots = [];
    private readonly List<AuditEntry> _auditEntries = [];

    private Submission(string countryCode, string title, Guid createdBy, DateTime createdAtUtc)
    {
        Id = Guid.CreateVersion7(createdAtUtc);
        CountryCode = countryCode;
        Title = title;
        Status = SubmissionStatus.Draft;
        CreatedBy = createdBy;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string CountryCode { get; private set; }
    public string Title { get; private set; }
    public SubmissionStatus Status { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DocumentFile? WorkingDocument { get; private set; }
    public Guid? AssignedReviewerId { get; private set; }
    public Guid? ApprovedSnapshotId { get; private set; }
    public Distribution? Distribution { get; private set; }
    public int Version { get; private set; }

    public IReadOnlyList<DocumentSnapshot> Snapshots => _snapshots.OrderBy(s => s.Version).ToList().AsReadOnly();

    public IReadOnlyList<AuditEntry> AuditEntries =>
        _auditEntries.OrderBy(e => e.SubmissionVersion).ToList().AsReadOnly();

    public DocumentSnapshot? LatestSnapshot => _snapshots.MaxBy(s => s.Version);

    public static Submission Create(string countryCode, string title, Guid editorId, DateTime nowUtc)
    {
        var submission = new Submission(
            Country.NormalizeCode(countryCode),
            Guard.RequiredText(title, MaxTitleLength, "Title"),
            Guard.RequiredId(editorId, nameof(editorId)),
            Guard.Utc(nowUtc, nameof(nowUtc)));

        submission.Record(AuditAction.Created, editorId, nowUtc, fromStatus: null);
        return submission;
    }

    public void UploadDocument(DocumentFile document, Guid editorId, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(document);
        Guard.RequiredId(editorId, nameof(editorId));
        Guard.Utc(nowUtc, nameof(nowUtc));
        EnsureEditable("upload a document");

        WorkingDocument = document;
        Record(AuditAction.DocumentUploaded, editorId, nowUtc, Status, contentId: document.ContentId);
    }

    public void AssignReviewer(Guid reviewerId, Guid editorId, DateTime nowUtc)
    {
        Guard.RequiredId(reviewerId, nameof(reviewerId));
        Guard.RequiredId(editorId, nameof(editorId));
        Guard.Utc(nowUtc, nameof(nowUtc));
        EnsureEditable("assign a reviewer");

        AssignedReviewerId = reviewerId;
        Record(AuditAction.ReviewerAssigned, editorId, nowUtc, Status, reviewerId: reviewerId);
    }

    public DocumentSnapshot SubmitForReview(Guid editorId, DateTime nowUtc)
    {
        Guard.RequiredId(editorId, nameof(editorId));
        Guard.Utc(nowUtc, nameof(nowUtc));
        EnsureEditable("submit for review");

        var document = WorkingDocument
            ?? throw new WorkflowConflictException("A document must be uploaded before submitting for review.");
        var reviewerId = AssignedReviewerId
            ?? throw new WorkflowConflictException("A reviewer must be assigned before submitting for review.");

        var snapshot = new DocumentSnapshot(Id, (LatestSnapshot?.Version ?? 0) + 1, document, editorId, nowUtc);
        var previousStatus = Status;

        _snapshots.Add(snapshot);
        Status = SubmissionStatus.InReview;
        Record(
            AuditAction.SubmittedForReview,
            editorId,
            nowUtc,
            previousStatus,
            snapshotId: snapshot.Id,
            contentId: document.ContentId,
            reviewerId: reviewerId);

        return snapshot;
    }

    public void Approve(Guid snapshotId, Guid reviewerId, string? comment, DateTime nowUtc)
    {
        Guard.Utc(nowUtc, nameof(nowUtc));
        var snapshot = EnsurePendingReview(snapshotId, reviewerId);
        var normalizedComment = Guard.OptionalText(comment, MaxCommentLength, "Comment");

        ApprovedSnapshotId = snapshot.Id;
        Status = SubmissionStatus.Approved;
        Record(
            AuditAction.Approved,
            reviewerId,
            nowUtc,
            SubmissionStatus.InReview,
            snapshotId: snapshot.Id,
            comment: normalizedComment);
    }

    public void ReturnForRevision(Guid snapshotId, Guid reviewerId, string comment, DateTime nowUtc)
    {
        Guard.Utc(nowUtc, nameof(nowUtc));
        var snapshot = EnsurePendingReview(snapshotId, reviewerId);
        var normalizedComment = Guard.RequiredText(comment, MaxCommentLength, "Comment");

        Status = SubmissionStatus.Returned;
        Record(
            AuditAction.ReturnedForRevision,
            reviewerId,
            nowUtc,
            SubmissionStatus.InReview,
            snapshotId: snapshot.Id,
            comment: normalizedComment);
    }

    public void CompleteDistribution(Guid recipientId, Guid editorId, DateTime nowUtc)
    {
        Guard.RequiredId(recipientId, nameof(recipientId));
        Guard.RequiredId(editorId, nameof(editorId));
        Guard.Utc(nowUtc, nameof(nowUtc));

        if (Status != SubmissionStatus.Approved)
        {
            throw new WorkflowConflictException(Status == SubmissionStatus.Distributed
                ? "The submission has already been distributed."
                : $"Distribution requires an approved submission, but the submission is {Status}.");
        }

        var approvedSnapshotId = ApprovedSnapshotId
            ?? throw new InvalidOperationException("An approved submission must reference its approved snapshot.");

        Distribution = new Distribution(recipientId, approvedSnapshotId, editorId, nowUtc);
        Status = SubmissionStatus.Distributed;
        Record(
            AuditAction.DistributionCompleted,
            editorId,
            nowUtc,
            SubmissionStatus.Approved,
            snapshotId: approvedSnapshotId,
            recipientId: recipientId);
    }

    private void EnsureEditable(string operation)
    {
        if (Status is not (SubmissionStatus.Draft or SubmissionStatus.Returned))
        {
            throw new WorkflowConflictException($"Cannot {operation} while the submission is {Status}.");
        }
    }

    private DocumentSnapshot EnsurePendingReview(Guid expectedSnapshotId, Guid reviewerId)
    {
        Guard.RequiredId(expectedSnapshotId, nameof(expectedSnapshotId));
        Guard.RequiredId(reviewerId, nameof(reviewerId));

        if (Status != SubmissionStatus.InReview)
        {
            throw new WorkflowConflictException($"A review decision requires a submission in review, but it is {Status}.");
        }

        if (reviewerId != AssignedReviewerId)
        {
            throw new ReviewerNotAssignedException();
        }

        var pendingSnapshot = LatestSnapshot
            ?? throw new InvalidOperationException("A submission in review must have a snapshot.");

        if (pendingSnapshot.Id != expectedSnapshotId)
        {
            throw new WorkflowConflictException(
                $"Snapshot {expectedSnapshotId} is not the snapshot currently pending review ({pendingSnapshot.Id}).");
        }

        return pendingSnapshot;
    }

    private void Record(
        AuditAction action,
        Guid actorId,
        DateTime nowUtc,
        SubmissionStatus? fromStatus,
        Guid? snapshotId = null,
        Guid? contentId = null,
        Guid? reviewerId = null,
        Guid? recipientId = null,
        string? comment = null)
    {
        Version++;
        _auditEntries.Add(new AuditEntry(
            Id,
            Version,
            action,
            actorId,
            nowUtc,
            fromStatus,
            Status,
            snapshotId,
            contentId,
            reviewerId,
            recipientId,
            comment));
    }
}
