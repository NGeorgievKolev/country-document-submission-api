using System.IO.Compression;
using System.Security.Cryptography;
using CountrySubmission.Application.Errors;
using CountrySubmission.Domain.Exceptions;

namespace CountrySubmission.IntegrationTests.Application;

public sealed class DocumentUploadTests : ApplicationTestBase
{
    public static TheoryData<string, string, string> InvalidUploads => new()
    {
        { "notes.txt", "text/plain", "pdf" },
        { "report.pdf", "application/octet-stream", "pdf" },
        { "report.pdf", PdfContentType, "docx" },
        { "report.docx", DocxContentType, "zip-without-word-part" },
        { "report.docx", DocxContentType, "pdf" },
        { "report.pdf", PdfContentType, "empty" },
        { "report.pdf", PdfContentType, "too-large" },
        { "", PdfContentType, "pdf" },
    };

    [Fact]
    public async Task Upload_StoresServerDerivedMetadataAndContent()
    {
        var submission = await CreateAsync(Editor);
        var content = Content(7);

        var uploaded = await UploadAsync(Editor, submission.Id, @"C:\fakepath\Annual Report.PDF", "Application/PDF; charset=binary", content);

        var document = uploaded.WorkingDocument!;
        Assert.Equal("Annual Report.PDF", document.FileName);
        Assert.Equal(PdfContentType, document.ContentType);
        Assert.Equal(content.Length, document.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(content)), document.Sha256Hash);
        Assert.Equal(2, uploaded.Version);
        Assert.Equal(1, await CountDocumentContentsAsync());
    }

    [Fact]
    public async Task Upload_AcceptsWordDocumentPackage()
    {
        var submission = await CreateAsync(Editor);

        var uploaded = await UploadAsync(Editor, submission.Id, "framework.docx", DocxContentType, CreateZip(includeWordPart: true));

        Assert.Equal(DocxContentType, uploaded.WorkingDocument!.ContentType);
    }

    [Fact]
    public async Task Upload_EveryUploadCreatesNewContentRecord()
    {
        var submission = await CreateAsync(Editor);

        await UploadPdfAsync(Editor, submission.Id, 1);
        await UploadPdfAsync(Editor, submission.Id, 1);

        Assert.Equal(2, await CountDocumentContentsAsync());
    }

    [Theory]
    [MemberData(nameof(InvalidUploads))]
    public async Task Upload_WithInvalidDocument_IsRejectedWithoutChanges(string fileName, string contentType, string contentKind)
    {
        var submission = await CreateAsync(Editor);

        await Assert.ThrowsAsync<RequestValidationException>(
            () => UploadAsync(Editor, submission.Id, fileName, contentType, ContentOf(contentKind)));

        var current = await GetAsync(Editor, submission.Id);
        Assert.Null(current.WorkingDocument);
        Assert.Equal(submission.Version, current.Version);
        Assert.Equal(0, await CountDocumentContentsAsync());
    }

    [Fact]
    public async Task Upload_DuringReview_IsRejectedWithoutStoringContent()
    {
        var inReview = await PrepareInReviewAsync();

        await Assert.ThrowsAsync<WorkflowConflictException>(() => UploadPdfAsync(Editor, inReview.Id, 2));

        Assert.Equal(1, await CountDocumentContentsAsync());
        Assert.Equal(inReview.Version, (await GetAsync(Editor, inReview.Id)).Version);
    }

    private static byte[] ContentOf(string kind) => kind switch
    {
        "pdf" => Content(1),
        "docx" => CreateZip(includeWordPart: true),
        "zip-without-word-part" => CreateZip(includeWordPart: false),
        "empty" => [],
        "too-large" => [.. Content(1), .. new byte[MaxUploadBytes]],
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    private static byte[] CreateZip(bool includeWordPart)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            archive.CreateEntry("[Content_Types].xml");
            archive.CreateEntry(includeWordPart ? "word/document.xml" : "data/sheet.xml");
        }

        return stream.ToArray();
    }
}
