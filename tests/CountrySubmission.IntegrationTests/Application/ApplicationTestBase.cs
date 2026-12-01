using CountrySubmission.Application;
using CountrySubmission.Application.Security;
using CountrySubmission.Application.Submissions;
using CountrySubmission.Application.Submissions.ApproveSubmission;
using CountrySubmission.Application.Submissions.AssignReviewer;
using CountrySubmission.Application.Submissions.CompleteDistribution;
using CountrySubmission.Application.Submissions.CreateSubmission;
using CountrySubmission.Application.Submissions.DownloadSnapshotDocument;
using CountrySubmission.Application.Submissions.GetEligibleRecipients;
using CountrySubmission.Application.Submissions.GetEligibleReviewers;
using CountrySubmission.Application.Submissions.GetSubmission;
using CountrySubmission.Application.Submissions.GetSubmissionHistory;
using CountrySubmission.Application.Submissions.GetSubmissionSnapshots;
using CountrySubmission.Application.Submissions.ListSubmissions;
using CountrySubmission.Application.Submissions.ReturnSubmissionForRevision;
using CountrySubmission.Application.Submissions.SubmitForReview;
using CountrySubmission.Application.Submissions.UploadDocument;
using CountrySubmission.Application.Users.GetCurrentUser;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Infrastructure;
using CountrySubmission.Infrastructure.Persistence;
using CountrySubmission.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.IntegrationTests.Application;

public abstract class ApplicationTestBase : PersistenceTestBase
{
    protected const long MaxUploadBytes = 4096;
    protected const string PdfContentType = "application/pdf";
    protected const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    protected static readonly Guid OtherReviewer = SeedData.NorthlandReviewer2Id;
    protected static readonly Guid SouthEditor = SeedData.SouthmereEditorId;
    protected static readonly Guid SouthReviewer = SeedData.SouthmereReviewerId;
    protected static readonly Guid DualRoleUser = SeedData.DualRoleUserId;
    protected static readonly Guid NoAccessUser = SeedData.NoAccessUserId;

    private ServiceProvider? _services;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new SteppingTimeProvider(At(0)));
        services.AddInfrastructure(Database.ConnectionString, AppContext.BaseDirectory);
        services.AddApplication(new DocumentUploadSettings { MaxSizeBytes = MaxUploadBytes });
        services.AddScoped<TestCurrentUser>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<TestCurrentUser>());

        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public override async ValueTask DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await base.DisposeAsync();
    }

    protected async Task<TResult> AsUserAsync<THandler, TResult>(
        Guid? userId,
        Func<THandler, CancellationToken, Task<TResult>> action)
        where THandler : notnull
    {
        var services = _services ?? throw new InvalidOperationException("Services have not been initialized.");
        await using var scope = services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TestCurrentUser>().UserId = userId;

        return await action(scope.ServiceProvider.GetRequiredService<THandler>(), CancellationToken);
    }

    protected Task<SubmissionResponse> CreateAsync(Guid? user, string countryCode = SeedData.Northland) =>
        AsUserAsync<CreateSubmissionHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new CreateSubmissionCommand(countryCode, "Country Partnership Framework"), ct));

    protected Task<SubmissionResponse> UploadPdfAsync(Guid? user, Guid submissionId, int number = 1) =>
        UploadAsync(user, submissionId, $"framework-v{number}.pdf", PdfContentType, Content(number));

    protected Task<SubmissionResponse> UploadAsync(
        Guid? user,
        Guid submissionId,
        string fileName,
        string contentType,
        byte[] content) =>
        AsUserAsync<UploadDocumentHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new UploadDocumentCommand(submissionId, fileName, contentType, new MemoryStream(content)), ct));

    protected Task<SubmissionResponse> AssignAsync(Guid? user, Guid submissionId, Guid reviewerId) =>
        AsUserAsync<AssignReviewerHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new AssignReviewerCommand(submissionId, reviewerId), ct));

    protected Task<SubmissionResponse> SubmitAsync(Guid? user, Guid submissionId) =>
        AsUserAsync<SubmitForReviewHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new SubmitForReviewCommand(submissionId), ct));

    protected Task<SubmissionResponse> ApproveAsync(Guid? user, Guid submissionId, Guid snapshotId, string? comment = null) =>
        AsUserAsync<ApproveSubmissionHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new ApproveSubmissionCommand(submissionId, snapshotId, comment), ct));

    protected Task<SubmissionResponse> ReturnAsync(Guid? user, Guid submissionId, Guid snapshotId, string comment = ReturnComment) =>
        AsUserAsync<ReturnSubmissionForRevisionHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new ReturnSubmissionForRevisionCommand(submissionId, snapshotId, comment), ct));

    protected Task<SubmissionResponse> DistributeAsync(Guid? user, Guid submissionId, Guid recipientId) =>
        AsUserAsync<CompleteDistributionHandler, SubmissionResponse>(user, (handler, ct) =>
            handler.HandleAsync(new CompleteDistributionCommand(submissionId, recipientId), ct));

    protected Task<SubmissionResponse> GetAsync(Guid? user, Guid submissionId) =>
        AsUserAsync<GetSubmissionHandler, SubmissionResponse>(user, (handler, ct) => handler.HandleAsync(submissionId, ct));

    protected Task<SubmissionListResponse> ListAsync(Guid? user, int page = 1, int pageSize = 20) =>
        AsUserAsync<ListSubmissionsHandler, SubmissionListResponse>(user, (handler, ct) =>
            handler.HandleAsync(new ListSubmissionsQuery(page, pageSize), ct));

    protected Task<IReadOnlyList<AuditEntryResponse>> HistoryAsync(Guid? user, Guid submissionId) =>
        AsUserAsync<GetSubmissionHistoryHandler, IReadOnlyList<AuditEntryResponse>>(user, (handler, ct) =>
            handler.HandleAsync(submissionId, ct));

    protected Task<IReadOnlyList<SnapshotResponse>> SnapshotsAsync(Guid? user, Guid submissionId) =>
        AsUserAsync<GetSubmissionSnapshotsHandler, IReadOnlyList<SnapshotResponse>>(user, (handler, ct) =>
            handler.HandleAsync(submissionId, ct));

    protected Task<SnapshotDocumentResponse> DownloadAsync(Guid? user, Guid submissionId, Guid snapshotId) =>
        AsUserAsync<DownloadSnapshotDocumentHandler, SnapshotDocumentResponse>(user, (handler, ct) =>
            handler.HandleAsync(new DownloadSnapshotDocumentQuery(submissionId, snapshotId), ct));

    protected Task<IReadOnlyList<EligibleReviewerResponse>> EligibleReviewersAsync(Guid? user, Guid submissionId) =>
        AsUserAsync<GetEligibleReviewersHandler, IReadOnlyList<EligibleReviewerResponse>>(user, (handler, ct) =>
            handler.HandleAsync(submissionId, ct));

    protected Task<IReadOnlyList<EligibleRecipientResponse>> EligibleRecipientsAsync(Guid? user, Guid submissionId) =>
        AsUserAsync<GetEligibleRecipientsHandler, IReadOnlyList<EligibleRecipientResponse>>(user, (handler, ct) =>
            handler.HandleAsync(submissionId, ct));

    protected Task<CurrentUserResponse> CurrentUserAsync(Guid? user) =>
        AsUserAsync<GetCurrentUserHandler, CurrentUserResponse>(user, (handler, ct) => handler.HandleAsync(ct));

    protected async Task<Guid> PrepareDraftAsync(Guid? editor = null)
    {
        var submission = await CreateAsync(editor ?? Editor);
        await UploadPdfAsync(Editor, submission.Id);
        await AssignAsync(Editor, submission.Id, Reviewer);
        return submission.Id;
    }

    protected async Task<SubmissionResponse> PrepareInReviewAsync()
    {
        var submissionId = await PrepareDraftAsync();
        return await SubmitAsync(Editor, submissionId);
    }

    protected async Task<SubmissionResponse> PrepareApprovedAsync()
    {
        var inReview = await PrepareInReviewAsync();
        return await ApproveAsync(Reviewer, inReview.Id, inReview.PendingReviewSnapshotId!.Value);
    }

    protected async Task ChangeRoleAsync(Guid userId, string countryCode, CountryRole role)
    {
        await using var dbContext = Database.CreateDbContext();
        await dbContext.CountryMemberships
            .Where(m => m.UserId == userId && m.CountryCode == countryCode)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.Role, role), CancellationToken);
    }

    protected async Task RemoveMembershipAsync(Guid userId, string countryCode)
    {
        await using var dbContext = Database.CreateDbContext();
        await dbContext.CountryMemberships
            .Where(m => m.UserId == userId && m.CountryCode == countryCode)
            .ExecuteDeleteAsync(CancellationToken);
    }

    protected async Task<int> CountDocumentContentsAsync()
    {
        await using var dbContext = Database.CreateDbContext();
        return await dbContext.DocumentContents.CountAsync(CancellationToken);
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public Guid? UserId { get; set; }
    }

    private sealed class SteppingTimeProvider(DateTime startUtc) : TimeProvider
    {
        private DateTimeOffset _next = new(startUtc);

        public override DateTimeOffset GetUtcNow()
        {
            var now = _next;
            _next = _next.AddSeconds(1);
            return now;
        }
    }
}
