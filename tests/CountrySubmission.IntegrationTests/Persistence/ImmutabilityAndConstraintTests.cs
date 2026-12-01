using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.IntegrationTests.Persistence;

public sealed class ImmutabilityAndConstraintTests : PersistenceTestBase
{
    private const int SqliteUniqueConstraintFailed = 2067;
    private const int SqliteForeignKeyConstraintFailed = 787;

    [Fact]
    public async Task ModifyingSnapshot_IsRejected()
    {
        var submissionId = await CreateInReviewAsync();

        await using (var dbContext = Database.CreateDbContext())
        {
            var snapshot = await dbContext.DocumentSnapshots.SingleAsync(CancellationToken);
            dbContext.Entry(snapshot).ComplexProperty(s => s.Document).Property(d => d.FileName).CurrentValue = "tampered.pdf";

            await AssertImmutabilityViolationAsync(dbContext);
        }

        Assert.Equal(DocumentFor(1), (await LoadAsync(submissionId)).Snapshots[0].Document);
    }

    [Fact]
    public async Task DeletingAuditEntry_IsRejected()
    {
        var submissionId = await CreateInReviewAsync();

        await using (var dbContext = Database.CreateDbContext())
        {
            dbContext.AuditEntries.Remove(await dbContext.AuditEntries.FirstAsync(CancellationToken));

            await AssertImmutabilityViolationAsync(dbContext);
        }

        Assert.Equal(4, (await LoadAsync(submissionId)).AuditEntries.Count);
    }

    [Fact]
    public async Task ModifyingOrDeletingDocumentContent_IsRejected()
    {
        await CreateDraftWithDocumentAsync();

        await using (var dbContext = Database.CreateDbContext())
        {
            var content = await dbContext.DocumentContents.SingleAsync(CancellationToken);
            dbContext.Entry(content).Property(c => c.Data).CurrentValue = [1, 2, 3];

            await AssertImmutabilityViolationAsync(dbContext);
        }

        await using (var dbContext = Database.CreateDbContext())
        {
            dbContext.DocumentContents.Remove(await dbContext.DocumentContents.SingleAsync(CancellationToken));

            await AssertImmutabilityViolationAsync(dbContext);
        }

        await using var verification = Database.CreateDbContext();
        Assert.Equal(
            Content(1),
            await new DocumentContentReader(verification).GetContentAsync(DocumentFor(1).ContentId, CancellationToken));
    }

    [Fact]
    public async Task SecondRoleForSameUserAndCountry_IsRejected()
    {
        await using var dbContext = Database.CreateDbContext();
        dbContext.CountryMemberships.Add(new CountryMembership(Editor, SeedData.Northland, CountryRole.Reviewer));

        await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.SaveChangesAsync(CancellationToken));
    }

    [Fact]
    public async Task DuplicateSnapshotVersionPerSubmission_IsRejectedByDatabase()
    {
        await CreateInReviewAsync();

        var exception = await Assert.ThrowsAsync<SqliteException>(() => DuplicateFirstRowAsync("DocumentSnapshots"));

        Assert.Equal(SqliteUniqueConstraintFailed, exception.SqliteExtendedErrorCode);
        Assert.Contains("DocumentSnapshots.SubmissionId, DocumentSnapshots.Version", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DuplicateAuditVersionPerSubmission_IsRejectedByDatabase()
    {
        await CreateInReviewAsync();

        var exception = await Assert.ThrowsAsync<SqliteException>(() => DuplicateFirstRowAsync("AuditEntries"));

        Assert.Equal(SqliteUniqueConstraintFailed, exception.SqliteExtendedErrorCode);
        Assert.Contains("AuditEntries.SubmissionId, AuditEntries.SubmissionVersion", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailedWrite_RollsBackAllChangesOfTheOperation()
    {
        var submissionId = await CreateReturnedAsync();
        var unknownReviewerId = Guid.Parse("dddddddd-0000-0000-0000-000000000001");

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => ExecuteAsync(submissionId, (submission, repository) =>
        {
            repository.AddDocumentContent(DocumentFor(2).ContentId, Content(2));
            submission.UploadDocument(DocumentFor(2), Editor, At(5));
            submission.AssignReviewer(unknownReviewerId, Editor, At(6));
            submission.SubmitForReview(Editor, At(7));
        }));

        Assert.Equal(SqliteForeignKeyConstraintFailed, Assert.IsType<SqliteException>(exception.InnerException).SqliteExtendedErrorCode);
        var reloaded = await LoadAsync(submissionId);
        Assert.Equal(SubmissionStatus.Returned, reloaded.Status);
        Assert.Equal(5, reloaded.Version);
        Assert.Equal(5, reloaded.AuditEntries.Count);
        Assert.Single(reloaded.Snapshots);
        Assert.Equal(DocumentFor(1), reloaded.WorkingDocument);
        Assert.Equal(Reviewer, reloaded.AssignedReviewerId);

        await using var dbContext = Database.CreateDbContext();
        Assert.Equal(1, await dbContext.DocumentContents.CountAsync(CancellationToken));
    }

    private static async Task AssertImmutabilityViolationAsync(CountrySubmissionDbContext dbContext)
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync(CancellationToken));
        Assert.Contains("records are immutable", exception.Message, StringComparison.Ordinal);
    }

    private async Task DuplicateFirstRowAsync(string table)
    {
        await using var dbContext = Database.CreateDbContext();

#pragma warning disable EF1002
        await dbContext.Database.ExecuteSqlRawAsync(
            $"""
            CREATE TEMP TABLE RowCopy AS SELECT * FROM "{table}" LIMIT 1;
            UPDATE RowCopy SET "Id" = 'EEEEEEEE-0000-0000-0000-000000000001';
            INSERT INTO "{table}" SELECT * FROM RowCopy;
            """,
            CancellationToken);
#pragma warning restore EF1002
    }
}
