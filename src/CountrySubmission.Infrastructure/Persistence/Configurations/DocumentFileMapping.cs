using CountrySubmission.Domain.Submissions;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Infrastructure.Persistence.Configurations;

internal static class DocumentFileMapping
{
    public static void Configure(ComplexPropertyBuilder<DocumentFile> builder)
    {
        builder.Property(d => d.ContentId);
        builder.Property(d => d.FileName).HasMaxLength(DocumentFile.MaxFileNameLength);
        builder.Property(d => d.ContentType).HasMaxLength(DocumentFile.MaxContentTypeLength);
        builder.Property(d => d.SizeBytes);
        builder.Property(d => d.Sha256Hash).HasMaxLength(DocumentFile.Sha256HexLength);
    }
}
