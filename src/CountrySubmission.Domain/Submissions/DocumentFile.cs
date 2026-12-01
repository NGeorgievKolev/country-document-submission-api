using CountrySubmission.Domain.Exceptions;

namespace CountrySubmission.Domain.Submissions;

public sealed record DocumentFile
{
    public const int MaxFileNameLength = 255;
    public const int MaxContentTypeLength = 100;
    public const int Sha256HexLength = 64;

    public DocumentFile(Guid contentId, string fileName, string contentType, long sizeBytes, string sha256Hash)
    {
        var normalizedFileName = Guard.RequiredText(fileName, MaxFileNameLength, "File name");
        if (normalizedFileName.IndexOfAny(['/', '\\']) >= 0)
        {
            throw new DomainValidationException("File name must not contain a directory path.");
        }

        if (sizeBytes <= 0)
        {
            throw new DomainValidationException("Document must not be empty.");
        }

        var normalizedHash = sha256Hash?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedHash.Length != Sha256HexLength || !normalizedHash.All(char.IsAsciiHexDigitLower))
        {
            throw new DomainValidationException("Content hash must be a hexadecimal SHA-256 value.");
        }

        ContentId = Guard.RequiredId(contentId, nameof(contentId));
        FileName = normalizedFileName;
        ContentType = Guard.RequiredText(contentType, MaxContentTypeLength, "Content type");
        SizeBytes = sizeBytes;
        Sha256Hash = normalizedHash;
    }

    public Guid ContentId { get; }
    public string FileName { get; }
    public string ContentType { get; }
    public long SizeBytes { get; }
    public string Sha256Hash { get; }
}
