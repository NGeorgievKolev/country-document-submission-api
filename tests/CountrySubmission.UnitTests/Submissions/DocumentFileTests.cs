using CountrySubmission.Domain.Exceptions;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.UnitTests.Submissions;

public sealed class DocumentFileTests
{
    private static readonly Guid s_contentId = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly string s_hash = new('a', DocumentFile.Sha256HexLength);

    [Fact]
    public void Constructor_NormalizesFileNameAndHash()
    {
        var document = new DocumentFile(s_contentId, " report.pdf ", "application/pdf", 10, s_hash.ToUpperInvariant());

        Assert.Equal("report.pdf", document.FileName);
        Assert.Equal(s_hash, document.Sha256Hash);
    }

    [Theory]
    [InlineData("", "application/pdf", 10)]
    [InlineData("../report.pdf", "application/pdf", 10)]
    [InlineData("folder\\report.pdf", "application/pdf", 10)]
    [InlineData("report.pdf", "", 10)]
    [InlineData("report.pdf", "application/pdf", 0)]
    public void Constructor_WithInvalidMetadata_IsRejected(string fileName, string contentType, long sizeBytes)
    {
        Assert.Throws<DomainValidationException>(
            () => new DocumentFile(s_contentId, fileName, contentType, sizeBytes, s_hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    public void Constructor_WithInvalidHash_IsRejected(string hash)
    {
        Assert.Throws<DomainValidationException>(
            () => new DocumentFile(s_contentId, "report.pdf", "application/pdf", 10, hash));
    }
}
