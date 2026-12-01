using System.IO.Compression;
using CountrySubmission.Application.Errors;

namespace CountrySubmission.Application.Submissions.UploadDocument;

internal static class DocumentContentValidator
{
    private static readonly Dictionary<string, string> s_contentTypesByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = DocumentContentTypes.Pdf,
        [".docx"] = DocumentContentTypes.Docx,
    };

    private static readonly byte[] s_pdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] s_zipSignature = [0x50, 0x4B, 0x03, 0x04];

    public static (string FileName, string ContentType) ValidateMetadata(string? fileName, string? declaredContentType)
    {
        var normalizedFileName = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/')).Trim();

        if (normalizedFileName.Length == 0
            || !s_contentTypesByExtension.TryGetValue(Path.GetExtension(normalizedFileName), out var contentType))
        {
            throw new RequestValidationException("Only PDF (.pdf) and Word (.docx) documents are accepted.");
        }

        var declaredMediaType = (declaredContentType ?? string.Empty).Split(';')[0].Trim();
        if (!string.Equals(declaredMediaType, contentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new RequestValidationException($"The content type of '{normalizedFileName}' must be '{contentType}'.");
        }

        return (normalizedFileName, contentType);
    }

    public static async Task<byte[]> ReadContentAsync(Stream content, long maxSizeBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int bytesRead;

        while ((bytesRead = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + bytesRead > maxSizeBytes)
            {
                throw new RequestValidationException($"The document exceeds the maximum size of {maxSizeBytes} bytes.");
            }

            buffer.Write(chunk, 0, bytesRead);
        }

        if (buffer.Length == 0)
        {
            throw new RequestValidationException("The document is empty.");
        }

        return buffer.ToArray();
    }

    public static void ValidateSignature(string contentType, byte[] content)
    {
        var isValid = contentType == DocumentContentTypes.Pdf
            ? content.AsSpan().StartsWith(s_pdfSignature)
            : IsWordDocument(content);

        if (!isValid)
        {
            throw new RequestValidationException("The file content does not match its declared document type.");
        }
    }

    private static bool IsWordDocument(byte[] content)
    {
        if (!content.AsSpan().StartsWith(s_zipSignature))
        {
            return false;
        }

        try
        {
            using var archive = new ZipArchive(new MemoryStream(content, writable: false), ZipArchiveMode.Read);
            return archive.GetEntry("[Content_Types].xml") is not null
                && archive.GetEntry("word/document.xml") is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}
