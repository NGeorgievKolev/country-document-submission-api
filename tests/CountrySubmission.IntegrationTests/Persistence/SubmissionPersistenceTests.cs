using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.IntegrationTests.Persistence;

public sealed class SubmissionPersistenceTests : PersistenceTestBase
{
    [Fact]
    public async Task Draft_RoundTripsStateWorkingDocumentAndUtcTimestamps()
    {
        var submissionId = await CreateDraftWithDocumentAsync();

        var submission = await LoadAsync(submissionId);

        Assert.Equal(SeedData.Northland, submission.CountryCode);
        Assert.Equal(SubmissionStatus.Draft, submission.Status);
        Assert.Equal(Editor, submission.CreatedBy);
        Assert.Equal(Reviewer, submission.AssignedReviewerId);
        Assert.Equal(DocumentFor(1), submission.WorkingDocument);
        Assert.Null(submission.Distribution);
        Assert.Equal(3, submission.Version);
        Assert.Equal(At(0), submission.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, submission.CreatedAtUtc.Kind);
        Assert.All(submission.AuditEntries, e => Assert.Equal(DateTimeKind.Utc, e.OccurredAtUtc.Kind));
    }

    [Fact]
    public async Task GetAsync_WithUnknownId_ReturnsNull()
    {
        await using var dbContext = Database.CreateDbContext();

        Assert.Null(await new SubmissionRepository(dbContext).GetAsync(Guid.Empty, CancellationToken));
    }

    [Fact]
    public async Task Resubmission_WithoutUpload_CreatesNextVersionReferencingSameContent()
    {
        var submissionId = await CreateReturnedAsync();

        await ExecuteAsync(submissionId, (submission, _) => submission.SubmitForReview(SecondEditor, At(5)));

        var reloaded = await LoadAsync(submissionId);
        Assert.Equal([1, 2], reloaded.Snapshots.Select(s => s.Version));
        Assert.Equal(DocumentFor(1), reloaded.Snapshots[0].Document);
        Assert.Equal(DocumentFor(1), reloaded.Snapshots[1].Document);
        Assert.Equal(Editor, reloaded.Snapshots[0].SubmittedBy);
        Assert.Equal(At(3), reloaded.Snapshots[0].SubmittedAtUtc);
        Assert.Equal(SecondEditor, reloaded.Snapshots[1].SubmittedBy);

        await using var dbContext = Database.CreateDbContext();
        Assert.Equal(1, await dbContext.DocumentContents.CountAsync(CancellationToken));
    }

    [Fact]
    public async Task Revision_ReplacesWorkingDocumentAndPreservesPreviousSnapshotAndContent()
    {
        var submissionId = await CreateReturnedAsync();

        await ExecuteAsync(submissionId, (submission, repository) =>
        {
            repository.AddDocumentContent(DocumentFor(2).ContentId, Content(2));
            submission.UploadDocument(DocumentFor(2), Editor, At(5));
            submission.SubmitForReview(Editor, At(6));
        });

        var reloaded = await LoadAsync(submissionId);
        Assert.Equal(DocumentFor(2), reloaded.WorkingDocument);
        Assert.Equal(DocumentFor(1), reloaded.Snapshots[0].Document);
        Assert.Equal(DocumentFor(2), reloaded.Snapshots[1].Document);

        await using var dbContext = Database.CreateDbContext();
        var contentReader = new DocumentContentReader(dbContext);
        Assert.Equal(Content(1), await contentReader.GetContentAsync(DocumentFor(1).ContentId, CancellationToken));
        Assert.Equal(Content(2), await contentReader.GetContentAsync(DocumentFor(2).ContentId, CancellationToken));
    }

    [Fact]
    public async Task ApprovalAndDistribution_PersistReferencesToTheApprovedSnapshot()
    {
        var submissionId = await CreateReturnedAsync();
        await ExecuteAsync(submissionId, (submission, _) => submission.SubmitForReview(Editor, At(5)));
        var secondSnapshotId = (await LoadAsync(submissionId)).LatestSnapshot!.Id;

        await ExecuteAsync(submissionId, (submission, _) => submission.Approve(secondSnapshotId, Reviewer, "Approved.", At(6)));
        await ExecuteAsync(submissionId, (submission, _) => submission.CompleteDistribution(Recipient, SecondEditor, At(7)));

        var reloaded = await LoadAsync(submissionId);
        Assert.Equal(SubmissionStatus.Distributed, reloaded.Status);
        Assert.Equal(secondSnapshotId, reloaded.ApprovedSnapshotId);
        Assert.NotNull(reloaded.Distribution);
        Assert.Equal(Recipient, reloaded.Distribution.RecipientId);
        Assert.Equal(secondSnapshotId, reloaded.Distribution.SnapshotId);
        Assert.Equal(SecondEditor, reloaded.Distribution.DistributedBy);
        Assert.Equal(At(7), reloaded.Distribution.DistributedAtUtc);
        Assert.Equal(DateTimeKind.Utc, reloaded.Distribution.DistributedAtUtc.Kind);
    }

    [Fact]
    public async Task AuditTrail_IsPersistedInDeterministicOrder()
    {
        var submissionId = await CreateReturnedAsync();
        await ExecuteAsync(submissionId, (submission, _) => submission.SubmitForReview(Editor, At(5)));

        var reloaded = await LoadAsync(submissionId);

        Assert.Equal(
            [
                AuditAction.Created,
                AuditAction.DocumentUploaded,
                AuditAction.ReviewerAssigned,
                AuditAction.SubmittedForReview,
                AuditAction.ReturnedForRevision,
                AuditAction.SubmittedForReview,
            ],
            reloaded.AuditEntries.Select(e => e.Action));
        Assert.Equal(Enumerable.Range(1, 6), reloaded.AuditEntries.Select(e => e.SubmissionVersion));
        Assert.Equal(reloaded.Version, reloaded.AuditEntries[^1].SubmissionVersion);

        var returned = reloaded.AuditEntries[4];
        Assert.Equal(Reviewer, returned.ActorId);
        Assert.Equal(SubmissionStatus.InReview, returned.FromStatus);
        Assert.Equal(SubmissionStatus.Returned, returned.ToStatus);
        Assert.Equal(reloaded.Snapshots[0].Id, returned.SnapshotId);
        Assert.Equal(ReturnComment, returned.Comment);
    }

    [Fact]
    public async Task GetAsync_LoadsCompleteAggregateWithoutDocumentContent()
    {
        var submissionId = await CreateReturnedAsync();
        var executedSql = new List<string>();

        await using var dbContext = Database.CreateDbContext(executedSql.Add);
        var submission = await new SubmissionRepository(dbContext).GetAsync(submissionId, CancellationToken);

        Assert.NotNull(submission);
        Assert.Single(submission.Snapshots);
        Assert.Equal(5, submission.AuditEntries.Count);
        Assert.Single(executedSql);
        Assert.DoesNotContain(executedSql, sql => sql.Contains("DocumentContents", StringComparison.Ordinal));
        Assert.Empty(dbContext.ChangeTracker.Entries<DocumentContent>());
    }
}
