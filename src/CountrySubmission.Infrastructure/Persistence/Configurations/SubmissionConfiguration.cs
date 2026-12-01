using CountrySubmission.Domain.Countries;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Submissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CountrySubmission.Infrastructure.Persistence.Configurations;

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.CountryCode).HasMaxLength(Country.CodeLength);
        builder.Property(s => s.Title).HasMaxLength(Submission.MaxTitleLength);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Version).IsConcurrencyToken();

        builder.ComplexProperty(s => s.WorkingDocument, DocumentFileMapping.Configure);

        builder.ComplexProperty(s => s.Distribution, distribution =>
        {
            distribution.Property(d => d.RecipientId);
            distribution.Property(d => d.SnapshotId);
            distribution.Property(d => d.DistributedBy);
            distribution.Property(d => d.DistributedAtUtc);
        });

        builder.HasOne<Country>().WithMany().HasForeignKey(s => s.CountryCode).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.AssignedReviewerId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Snapshots)
            .WithOne()
            .HasForeignKey(snapshot => snapshot.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(s => s.Snapshots).HasField("_snapshots").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(s => s.AuditEntries)
            .WithOne()
            .HasForeignKey(entry => entry.SubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(s => s.AuditEntries).HasField("_auditEntries").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(s => s.LatestSnapshot);
    }
}
