using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Infrastructure.Persistence.Configurations;

internal sealed class DocumentSnapshotConfiguration : IEntityTypeConfiguration<DocumentSnapshot>
{
    public void Configure(EntityTypeBuilder<DocumentSnapshot> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasIndex(s => new { s.SubmissionId, s.Version }).IsUnique();

        builder.ComplexProperty(s => s.Document, DocumentFileMapping.Configure);

        builder.HasOne<User>().WithMany().HasForeignKey(s => s.SubmittedBy).OnDelete(DeleteBehavior.Restrict);
    }
}
