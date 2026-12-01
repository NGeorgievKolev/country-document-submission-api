using CountrySubmission.Application.Submissions;
using CountrySubmission.Application.Submissions.DownloadSnapshotDocument;
using CountrySubmission.Application.Submissions.GetEligibleRecipients;
using CountrySubmission.Application.Submissions.GetEligibleReviewers;
using CountrySubmission.Application.Submissions.GetSubmission;
using CountrySubmission.Application.Submissions.GetSubmissionHistory;
using CountrySubmission.Application.Submissions.GetSubmissionSnapshots;
using CountrySubmission.Application.Submissions.ListSubmissions;
using CountrySubmission.Application.Submissions.UploadDocument;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CountrySubmission.Api.Endpoints;

internal static class SubmissionQueryEndpoints
{
    public const string GetSubmissionRouteName = "GetSubmission";

    public static void MapSubmissionQueryEndpoints(this RouteGroupBuilder submissions)
    {
        submissions.MapGet("/", ListAsync)
            .WithName("ListSubmissions")
            .WithSummary("List submissions of the caller's countries, newest first.");

        submissions.MapGet("/{id:guid}", GetAsync)
            .WithName(GetSubmissionRouteName)
            .WithSummary("Get a submission, including the snapshot pending review.");

        submissions.MapGet("/{id:guid}/history", GetHistoryAsync)
            .WithName("GetSubmissionHistory")
            .WithSummary("Get the audit trail in the order the actions happened.");

        submissions.MapGet("/{id:guid}/snapshots", GetSnapshotsAsync)
            .WithName("GetSubmissionSnapshots")
            .WithSummary("Get the immutable document snapshots by version.");

        submissions.MapGet("/{id:guid}/snapshots/{snapshotId:guid}/document", DownloadSnapshotDocumentAsync)
            .WithName("DownloadSnapshotDocument")
            .WithSummary("Download the document exactly as it was submitted in the snapshot.")
            .Produces<byte[]>(
                StatusCodes.Status200OK,
                DocumentContentTypes.Pdf,
                DocumentContentTypes.Docx);

        submissions.MapGet("/{id:guid}/eligible-reviewers", GetEligibleReviewersAsync)
            .WithName("GetEligibleReviewers")
            .WithSummary("List Country Reviewers who can be assigned to the submission.");

        submissions.MapGet("/{id:guid}/eligible-recipients", GetEligibleRecipientsAsync)
            .WithName("GetEligibleRecipients")
            .WithSummary("List recipients of the submission's country.");
    }

    private static async Task<Ok<SubmissionListResponse>> ListAsync(
        ListSubmissionsHandler handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = ListSubmissionsQuery.DefaultPageSize) =>
        TypedResults.Ok(await handler.HandleAsync(new ListSubmissionsQuery(page, pageSize), cancellationToken));

    private static async Task<Ok<SubmissionResponse>> GetAsync(
        Guid id,
        GetSubmissionHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(id, cancellationToken));

    private static async Task<Ok<IReadOnlyList<AuditEntryResponse>>> GetHistoryAsync(
        Guid id,
        GetSubmissionHistoryHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(id, cancellationToken));

    private static async Task<Ok<IReadOnlyList<SnapshotResponse>>> GetSnapshotsAsync(
        Guid id,
        GetSubmissionSnapshotsHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(id, cancellationToken));

    private static async Task<FileContentHttpResult> DownloadSnapshotDocumentAsync(
        Guid id,
        Guid snapshotId,
        DownloadSnapshotDocumentHandler handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var document = await handler.HandleAsync(new DownloadSnapshotDocumentQuery(id, snapshotId), cancellationToken);

        httpContext.Response.Headers.XContentTypeOptions = "nosniff";
        return TypedResults.File(document.Content, document.ContentType, document.FileName);
    }

    private static async Task<Ok<IReadOnlyList<EligibleReviewerResponse>>> GetEligibleReviewersAsync(
        Guid id,
        GetEligibleReviewersHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(id, cancellationToken));

    private static async Task<Ok<IReadOnlyList<EligibleRecipientResponse>>> GetEligibleRecipientsAsync(
        Guid id,
        GetEligibleRecipientsHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(id, cancellationToken));
}
