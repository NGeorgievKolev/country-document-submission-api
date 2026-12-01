using CountrySubmission.Domain.Countries;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Recipients;
using CountrySubmission.Domain.Submissions;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Infrastructure.Persistence;

public sealed class CountrySubmissionDbContext(DbContextOptions<CountrySubmissionDbContext> options) : DbContext(options)
{
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<DocumentSnapshot> DocumentSnapshots => Set<DocumentSnapshot>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<DocumentContent> DocumentContents => Set<DocumentContent>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<User> Users => Set<User>();
    public DbSet<CountryMembership> CountryMemberships => Set<CountryMembership>();
    public DbSet<Recipient> Recipients => Set<Recipient>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureImmutableRecordsAreUnchanged();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnsureImmutableRecordsAreUnchanged();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CountrySubmissionDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    private void EnsureImmutableRecordsAreUnchanged()
    {
        var violation = ChangeTracker.Entries()
            .FirstOrDefault(entry =>
                entry.Entity is DocumentSnapshot or AuditEntry or DocumentContent
                && entry.State is EntityState.Modified or EntityState.Deleted);

        if (violation is not null)
        {
            throw new InvalidOperationException(
                $"{violation.Metadata.ClrType.Name} records are immutable and cannot be {violation.State.ToString().ToLowerInvariant()}.");
        }
    }
}
