using CountrySubmission.Application.Persistence;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.IntegrationTests.Persistence;

public sealed class ConcurrencyTests : PersistenceTestBase
{
    [Fact]
    public async Task ConflictingReviewDecisions_SecondWriterIsRejectedAndFirstDecisionIsKept()
    {
        var submissionId = await CreateInReviewAsync();

        await using var firstContext = Database.CreateDbContext();
        await using var secondContext = Database.CreateDbContext();
        var firstRepository = new SubmissionRepository(firstContext);
        var secondRepository = new SubmissionRepository(secondContext);
        var first = (await firstRepository.GetAsync(submissionId, CancellationToken))!;
        var second = (await secondRepository.GetAsync(submissionId, CancellationToken))!;

        first.Approve(first.LatestSnapshot!.Id, Reviewer, null, At(10));
        await firstRepository.SaveChangesAsync(CancellationToken);

        second.ReturnForRevision(second.LatestSnapshot!.Id, Reviewer, "Conflicting decision.", At(11));
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => secondRepository.SaveChangesAsync(CancellationToken));

        var reloaded = await LoadAsync(submissionId);
        Assert.Equal(SubmissionStatus.Approved, reloaded.Status);
        Assert.Equal(5, reloaded.Version);
        Assert.Equal(AuditAction.Approved, reloaded.AuditEntries[^1].Action);
        Assert.DoesNotContain(reloaded.AuditEntries, e => e.Action == AuditAction.ReturnedForRevision);
    }

    [Fact]
    public async Task StaleVersion_IsDetectedByConcurrencyTokenAndRollsBackAppendedAudit()
    {
        var submissionId = await CreateInReviewAsync();

        await using var dbContext = Database.CreateDbContext();
        var repository = new SubmissionRepository(dbContext);
        var submission = (await repository.GetAsync(submissionId, CancellationToken))!;

        await using (var otherWriter = Database.CreateDbContext())
        {
            await otherWriter.Submissions
                .Where(s => s.Id == submissionId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.Version, s => s.Version + 1), CancellationToken);
        }

        submission.Approve(submission.LatestSnapshot!.Id, Reviewer, null, At(10));
        var exception = await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => repository.SaveChangesAsync(CancellationToken));

        Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
        var reloaded = await LoadAsync(submissionId);
        Assert.Equal(SubmissionStatus.InReview, reloaded.Status);
        Assert.Equal(4, reloaded.AuditEntries.Count);
        Assert.Null(reloaded.ApprovedSnapshotId);
    }

    [Fact]
    public async Task UnrelatedUniqueViolation_IsNotReportedAsConcurrencyConflict()
    {
        var submissionId = await CreateReturnedAsync();

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => ExecuteAsync(submissionId, (submission, repository) =>
        {
            repository.AddDocumentContent(DocumentFor(1).ContentId, Content(2));
            submission.UploadDocument(DocumentFor(1), Editor, At(5));
        }));

        Assert.Contains("DocumentContents.Id", exception.InnerException?.Message, StringComparison.Ordinal);
        Assert.Equal(5, (await LoadAsync(submissionId)).Version);
    }

    [Fact]
    public async Task ConflictingResubmissions_RollBackSnapshotAuditAndContentOfSecondWriter()
    {
        var submissionId = await CreateReturnedAsync();

        await using var firstContext = Database.CreateDbContext();
        await using var secondContext = Database.CreateDbContext();
        var firstRepository = new SubmissionRepository(firstContext);
        var secondRepository = new SubmissionRepository(secondContext);
        var first = (await firstRepository.GetAsync(submissionId, CancellationToken))!;
        var second = (await secondRepository.GetAsync(submissionId, CancellationToken))!;

        first.SubmitForReview(Editor, At(10));
        await firstRepository.SaveChangesAsync(CancellationToken);

        secondRepository.AddDocumentContent(DocumentFor(2).ContentId, Content(2));
        second.UploadDocument(DocumentFor(2), SecondEditor, At(11));
        second.SubmitForReview(SecondEditor, At(12));
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => secondRepository.SaveChangesAsync(CancellationToken));

        var reloaded = await LoadAsync(submissionId);
        var snapshot = Assert.Single(reloaded.Snapshots, s => s.Version == 2);
        Assert.Equal(Editor, snapshot.SubmittedBy);
        Assert.Equal(DocumentFor(1), snapshot.Document);
        Assert.Equal(DocumentFor(1), reloaded.WorkingDocument);
        Assert.Equal(6, reloaded.Version);
        Assert.Equal(6, reloaded.AuditEntries.Count);

        await using var verification = Database.CreateDbContext();
        Assert.Equal(1, await verification.DocumentContents.CountAsync(CancellationToken));
    }
}
