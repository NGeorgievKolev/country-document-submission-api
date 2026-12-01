using CountrySubmission.Application.Security;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CountrySubmission.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, DocumentUploadSettings uploadSettings)
    {
        if (uploadSettings.MaxSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(uploadSettings), "The maximum document size must be positive.");
        }

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(uploadSettings);
        services.AddScoped<CountryAuthorization>();

        services.AddScoped<CreateSubmissionHandler>();
        services.AddScoped<UploadDocumentHandler>();
        services.AddScoped<AssignReviewerHandler>();
        services.AddScoped<SubmitForReviewHandler>();
        services.AddScoped<ApproveSubmissionHandler>();
        services.AddScoped<ReturnSubmissionForRevisionHandler>();
        services.AddScoped<CompleteDistributionHandler>();

        services.AddScoped<GetSubmissionHandler>();
        services.AddScoped<ListSubmissionsHandler>();
        services.AddScoped<GetSubmissionHistoryHandler>();
        services.AddScoped<GetSubmissionSnapshotsHandler>();
        services.AddScoped<DownloadSnapshotDocumentHandler>();
        services.AddScoped<GetEligibleReviewersHandler>();
        services.AddScoped<GetEligibleRecipientsHandler>();
        services.AddScoped<GetCurrentUserHandler>();

        return services;
    }
}
