using CountrySubmission.Application.Persistence;
using CountrySubmission.Domain.Submissions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Infrastructure.Persistence;

public sealed class SubmissionRepository(CountrySubmissionDbContext dbContext) : ISubmissionRepository
{
    private const int SqliteUniqueConstraintFailed = 2067;

    private static readonly string[] s_versionConstraints =
    [
        "DocumentSnapshots.SubmissionId, DocumentSnapshots.Version",
        "AuditEntries.SubmissionId, AuditEntries.SubmissionVersion",
    ];

    public Task<Submission?> GetAsync(Guid submissionId, CancellationToken cancellationToken) =>
        dbContext.Submissions
            .Include(s => s.Snapshots)
            .Include(s => s.AuditEntries)
            .AsSingleQuery()
            .SingleOrDefaultAsync(s => s.Id == submissionId, cancellationToken);

    public void Add(Submission submission) => dbContext.Submissions.Add(submission);

    public void AddDocumentContent(Guid contentId, byte[] content) =>
        dbContext.DocumentContents.Add(new DocumentContent(contentId, content));

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception) when (IsVersionConflict(exception))
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    private static bool IsVersionConflict(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueConstraintFailed } sqliteException
        && s_versionConstraints.Any(constraint => sqliteException.Message.Contains(constraint, StringComparison.Ordinal));
}
