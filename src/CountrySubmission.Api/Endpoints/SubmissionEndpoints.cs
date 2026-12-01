using CountrySubmission.Application.Submissions;
using CountrySubmission.Application.Submissions.ApproveSubmission;
using CountrySubmission.Application.Submissions.AssignReviewer;
using CountrySubmission.Application.Submissions.CompleteDistribution;
using CountrySubmission.Application.Submissions.CreateSubmission;
using CountrySubmission.Application.Submissions.ReturnSubmissionForRevision;
using CountrySubmission.Application.Submissions.SubmitForReview;
using CountrySubmission.Application.Submissions.UploadDocument;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CountrySubmission.Api.Endpoints;

internal static class SubmissionEndpoints
{
    private const long MultipartOverheadBytes = 64 * 1024;

    public static void MapSubmissionEndpoints(this IEndpointRouteBuilder app, DocumentUploadSettings uploadSettings)
    {
        var submissions = app.MapGroup("/api/submissions").WithTags("Submissions");

        submissions.MapPost("/", CreateAsync)
            .WithName("CreateSubmission")
            .WithSummary("Create a submission in a country where the caller is a Country Editor.");

        var uploadLimit = uploadSettings.MaxSizeBytes + MultipartOverheadBytes;
        submissions.MapPut("/{id:guid}/document", UploadDocumentAsync)
            .WithName("UploadDocument")
            .WithSummary("Upload or replace the working document (PDF or DOCX) as multipart/form-data field 'file'.")
            .WithMetadata(new RequestSizeLimitAttribute(uploadLimit))
            .WithFormOptions(multipartBodyLengthLimit: uploadLimit)
            .DisableAntiforgery();

        submissions.MapPut("/{id:guid}/reviewer", AssignReviewerAsync)
            .WithName("AssignReviewer")
            .WithSummary("Assign a Country Reviewer of the submission's country.");

        submissions.MapPost("/{id:guid}/submit", SubmitForReviewAsync)
            .WithName("SubmitForReview")
            .WithSummary("Submit the working document for review, creating a new immutable snapshot.");

        submissions.MapPost("/{id:guid}/approve", ApproveAsync)
            .WithName("ApproveSubmission")
            .WithSummary("Approve the snapshot pending review. Only the assigned reviewer may approve.");

        submissions.MapPost("/{id:guid}/return", ReturnForRevisionAsync)
            .WithName("ReturnSubmissionForRevision")
            .WithSummary("Return the snapshot pending review with a required comment.");

        submissions.MapPost("/{id:guid}/distribute", CompleteDistributionAsync)
            .WithName("CompleteDistribution")
            .WithSummary("Distribute the approved snapshot to a recipient of the submission's country.");

        submissions.MapSubmissionQueryEndpoints();
    }

    private static async Task<CreatedAtRoute<SubmissionResponse>> CreateAsync(
        CreateSubmissionRequest request,
        CreateSubmissionHandler handler,
        CancellationToken cancellationToken)
    {
        var response = await handler.HandleAsync(
            new CreateSubmissionCommand(request.CountryCode ?? string.Empty, request.Title ?? string.Empty),
            cancellationToken);

        return TypedResults.CreatedAtRoute(response, SubmissionQueryEndpoints.GetSubmissionRouteName, new { id = response.Id });
    }

    private static async Task<Ok<SubmissionResponse>> UploadDocumentAsync(
        Guid id,
        IFormFile file,
        UploadDocumentHandler handler,
        CancellationToken cancellationToken)
    {
        await using var content = file.OpenReadStream();
        var response = await handler.HandleAsync(
            new UploadDocumentCommand(id, file.FileName, file.ContentType, content),
            cancellationToken);

        return TypedResults.Ok(response);
    }

    private static async Task<Ok<SubmissionResponse>> AssignReviewerAsync(
        Guid id,
        AssignReviewerRequest request,
        AssignReviewerHandler handler,
        CancellationToken cancellationToken)
    {
        var reviewerId = RequestValidation.RequiredId(request.ReviewerId, nameof(request.ReviewerId));
        return TypedResults.Ok(await handler.HandleAsync(new AssignReviewerCommand(id, reviewerId), cancellationToken));
    }

    private static async Task<Ok<SubmissionResponse>> SubmitForReviewAsync(
        Guid id,
        SubmitForReviewHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(new SubmitForReviewCommand(id), cancellationToken));

    private static async Task<Ok<SubmissionResponse>> ApproveAsync(
        Guid id,
        ApproveSubmissionRequest request,
        ApproveSubmissionHandler handler,
        CancellationToken cancellationToken)
    {
        var snapshotId = RequestValidation.RequiredId(request.SnapshotId, nameof(request.SnapshotId));
        var response = await handler.HandleAsync(
            new ApproveSubmissionCommand(id, snapshotId, request.Comment),
            cancellationToken);

        return TypedResults.Ok(response);
    }

    private static async Task<Ok<SubmissionResponse>> ReturnForRevisionAsync(
        Guid id,
        ReturnSubmissionRequest request,
        ReturnSubmissionForRevisionHandler handler,
        CancellationToken cancellationToken)
    {
        var snapshotId = RequestValidation.RequiredId(request.SnapshotId, nameof(request.SnapshotId));
        var response = await handler.HandleAsync(
            new ReturnSubmissionForRevisionCommand(id, snapshotId, request.Comment ?? string.Empty),
            cancellationToken);

        return TypedResults.Ok(response);
    }

    private static async Task<Ok<SubmissionResponse>> CompleteDistributionAsync(
        Guid id,
        CompleteDistributionRequest request,
        CompleteDistributionHandler handler,
        CancellationToken cancellationToken)
    {
        var recipientId = RequestValidation.RequiredId(request.RecipientId, nameof(request.RecipientId));
        return TypedResults.Ok(await handler.HandleAsync(new CompleteDistributionCommand(id, recipientId), cancellationToken));
    }
}
