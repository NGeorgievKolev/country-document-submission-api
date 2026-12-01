namespace CountrySubmission.Application.Submissions.UploadDocument;

public sealed class DocumentUploadSettings
{
    public const long DefaultMaxSizeBytes = 10 * 1024 * 1024;

    public long MaxSizeBytes { get; init; } = DefaultMaxSizeBytes;
}
