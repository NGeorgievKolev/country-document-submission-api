using System.Security.Cryptography;
using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.Application.Submissions.UploadDocument;

public sealed record UploadDocumentCommand(Guid SubmissionId, string FileName, string ContentType, Stream Content);

public sealed class UploadDocumentHandler(
    ISubmissionRepository submissions,
    CountryAuthorization authorization,
    DocumentUploadSettings settings,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(UploadDocumentCommand command, CancellationToken cancellationToken)
    {
        var submission = await submissions.GetAsync(command.SubmissionId, cancellationToken)
            ?? throw NotFoundException.Submission(command.SubmissionId);
        await authorization.EnsureEditorAsync(submission, cancellationToken);

        var (fileName, contentType) = DocumentContentValidator.ValidateMetadata(command.FileName, command.ContentType);
        var content = await DocumentContentValidator.ReadContentAsync(command.Content, settings.MaxSizeBytes, cancellationToken);
        DocumentContentValidator.ValidateSignature(contentType, content);

        var now = timeProvider.GetUtcNow();
        var document = new DocumentFile(
            Guid.CreateVersion7(now),
            fileName,
            contentType,
            content.LongLength,
            Convert.ToHexStringLower(SHA256.HashData(content)));

        submission.UploadDocument(document, authorization.CurrentUserId, now.UtcDateTime);
        submissions.AddDocumentContent(document.ContentId, content);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
