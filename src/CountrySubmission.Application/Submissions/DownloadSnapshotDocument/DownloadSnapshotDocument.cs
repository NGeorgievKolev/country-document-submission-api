using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.DownloadSnapshotDocument;

public sealed record DownloadSnapshotDocumentQuery(Guid SubmissionId, Guid SnapshotId);

public sealed record SnapshotDocumentResponse(string FileName, string ContentType, string Sha256Hash, byte[] Content);

public sealed class DownloadSnapshotDocumentHandler(
    ISubmissionRepository submissions,
    IDocumentContentReader contentReader,
    CountryAuthorization authorization)
{
    public async Task<SnapshotDocumentResponse> HandleAsync(
        DownloadSnapshotDocumentQuery query,
        CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(query.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(query.SubmissionId);
        await authorization.EnsureCanReadAsync(submission, cancellationToken);

        var snapshot = submission.Snapshots.SingleOrDefault(s => s.Id == query.SnapshotId)
            ?? throw NotFoundException.Snapshot(query.SnapshotId);

        var content = await contentReader.GetContentAsync(snapshot.Document.ContentId, cancellationToken)
            ?? throw new InvalidOperationException($"Content of snapshot {snapshot.Id} is missing.");

        return new SnapshotDocumentResponse(
            snapshot.Document.FileName,
            snapshot.Document.ContentType,
            snapshot.Document.Sha256Hash,
            content);
    }
}
