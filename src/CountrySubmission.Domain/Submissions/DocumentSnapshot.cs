namespace CountrySubmission.Domain.Submissions;

public sealed class DocumentSnapshot
{
    private DocumentSnapshot()
    {
        Document = null!;
    }

    internal DocumentSnapshot(Guid submissionId, int version, DocumentFile document, Guid submittedBy, DateTime submittedAtUtc)
    {
        Id = Guid.CreateVersion7(submittedAtUtc);
        SubmissionId = submissionId;
        Version = version;
        Document = document;
        SubmittedBy = submittedBy;
        SubmittedAtUtc = submittedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid SubmissionId { get; private set; }
    public int Version { get; private set; }
    public DocumentFile Document { get; private set; }
    public Guid SubmittedBy { get; private set; }
    public DateTime SubmittedAtUtc { get; private set; }
}
