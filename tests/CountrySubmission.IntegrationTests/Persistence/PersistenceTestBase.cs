using System.Security.Cryptography;
using System.Text;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;

namespace CountrySubmission.IntegrationTests.Persistence;

public abstract class PersistenceTestBase : IAsyncLifetime
{
    protected const string ReturnComment = "Please update the budget annex.";

    protected static readonly Guid Editor = SeedData.NorthlandEditor1Id;
    protected static readonly Guid SecondEditor = SeedData.NorthlandEditor2Id;
    protected static readonly Guid Reviewer = SeedData.NorthlandReviewer1Id;
    protected static readonly Guid Recipient = SeedData.NorthlandFinanceRecipientId;

    private static readonly DateTime s_start = new(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    private SqliteTestDatabase? _database;

    protected SqliteTestDatabase Database =>
        _database ?? throw new InvalidOperationException("The test database has not been initialized.");

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public virtual async ValueTask InitializeAsync() => _database = await SqliteTestDatabase.CreateAsync(CancellationToken);

    public virtual async ValueTask DisposeAsync()
    {
        if (_database is not null)
        {
            await _database.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    protected static DateTime At(int minute) => s_start.AddMinutes(minute);

    protected static byte[] Content(int number) => Encoding.UTF8.GetBytes($"%PDF-1.7 fictional document {number}");

    protected static DocumentFile DocumentFor(int number) => new(
        Guid.Parse($"c1000000-0000-0000-0000-{number:D12}"),
        $"framework-v{number}.pdf",
        "application/pdf",
        Content(number).Length,
        Convert.ToHexStringLower(SHA256.HashData(Content(number))));

    protected async Task ExecuteAsync(Guid submissionId, Action<Submission, SubmissionRepository> operation)
    {
        await using var dbContext = Database.CreateDbContext();
        var repository = new SubmissionRepository(dbContext);
        var submission = await repository.GetAsync(submissionId, CancellationToken)
            ?? throw new InvalidOperationException($"Submission {submissionId} was not found.");

        operation(submission, repository);
        await repository.SaveChangesAsync(CancellationToken);
    }

    protected async Task<Submission> LoadAsync(Guid submissionId)
    {
        await using var dbContext = Database.CreateDbContext();
        return await new SubmissionRepository(dbContext).GetAsync(submissionId, CancellationToken)
            ?? throw new InvalidOperationException($"Submission {submissionId} was not found.");
    }

    protected async Task<Guid> CreateDraftWithDocumentAsync()
    {
        await using var dbContext = Database.CreateDbContext();
        var repository = new SubmissionRepository(dbContext);

        var submission = Submission.Create(SeedData.Northland, "Country Partnership Framework", Editor, At(0));
        repository.AddDocumentContent(DocumentFor(1).ContentId, Content(1));
        submission.UploadDocument(DocumentFor(1), Editor, At(1));
        submission.AssignReviewer(Reviewer, Editor, At(2));
        repository.Add(submission);

        await repository.SaveChangesAsync(CancellationToken);
        return submission.Id;
    }

    protected async Task<Guid> CreateInReviewAsync()
    {
        var submissionId = await CreateDraftWithDocumentAsync();
        await ExecuteAsync(submissionId, (submission, _) => submission.SubmitForReview(Editor, At(3)));
        return submissionId;
    }

    protected async Task<Guid> CreateReturnedAsync()
    {
        var submissionId = await CreateInReviewAsync();
        await ExecuteAsync(submissionId, (submission, _) =>
            submission.ReturnForRevision(submission.LatestSnapshot!.Id, Reviewer, ReturnComment, At(4)));
        return submissionId;
    }
}
