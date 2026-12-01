using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Submissions;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class HttpErrorHandlingTests : ApiTestBase
{
    [Theory]
    [InlineData("malformed-json", HttpStatusCode.BadRequest)]
    [InlineData("missing-body", HttpStatusCode.BadRequest)]
    [InlineData("unsupported-media-type", HttpStatusCode.UnsupportedMediaType)]
    [InlineData("invalid-guid-in-body", HttpStatusCode.BadRequest)]
    [InlineData("missing-required-id", HttpStatusCode.BadRequest)]
    [InlineData("invalid-guid-in-route", HttpStatusCode.NotFound)]
    [InlineData("invalid-query-value", HttpStatusCode.BadRequest)]
    [InlineData("comment-too-long", HttpStatusCode.BadRequest)]
    [InlineData("upload-as-json", HttpStatusCode.UnsupportedMediaType)]
    [InlineData("upload-without-file", HttpStatusCode.BadRequest)]
    [InlineData("upload-empty-file", HttpStatusCode.BadRequest)]
    [InlineData("upload-too-large", HttpStatusCode.BadRequest)]
    [InlineData("upload-wrong-signature", HttpStatusCode.BadRequest)]
    public async Task InvalidRequest_ReturnsClientErrorProblemWithoutChanges(string scenario, HttpStatusCode expectedStatus)
    {
        var (submissionId, snapshotId) = await PrepareInReviewAsync();
        var draft = await CreateSubmissionAsync(CreateClient(NorthEditor));
        var draftBefore = await GetAsEditorAsync(draft.Id);
        var inReviewBefore = await GetAsEditorAsync(submissionId);
        var contentRecords = await CountDocumentContentsAsync();

        var response = await SendInvalidRequestAsync(scenario, draft.Id, submissionId, snapshotId);

        await ReadProblemAsync(response, expectedStatus);
        Assert.Equal(draftBefore, await GetAsEditorAsync(draft.Id));
        Assert.Equal(inReviewBefore, await GetAsEditorAsync(submissionId));
        Assert.Equal(contentRecords, await CountDocumentContentsAsync());
    }

    [Fact]
    public async Task UnexpectedFailure_Returns500WithoutInternalDetails()
    {
        using var client = CreateClient(
            NorthEditor,
            services => services.AddScoped<ISubmissionQueries, FailingSubmissionQueries>());

        var response = await client.GetAsync("/api/submissions", CancellationToken);

        var body = await response.Content.ReadAsStringAsync(CancellationToken);
        var problem = await ReadProblemAsync(response, HttpStatusCode.InternalServerError);
        Assert.Equal("An unexpected error occurred.", problem.Detail);
        Assert.DoesNotContain("SELECT", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"C:\", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(nameof(InvalidOperationException), body, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(FailingSubmissionQueries), body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("application/xml")]
    public async Task ErrorWithNonJsonAcceptHeader_StillReturnsProblemDetails(string accept)
    {
        using var client = CreateClient(SouthEditor);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        var (submissionId, _) = await PrepareInReviewAsync();

        var response = await client.GetAsync($"/api/submissions/{submissionId}", CancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal($"Submission '{submissionId}' was not found.", problem.Detail);
    }

    [Theory]
    [InlineData("text/html", "missing-identity", HttpStatusCode.Unauthorized)]
    [InlineData("application/xml", "missing-identity", HttpStatusCode.Unauthorized)]
    [InlineData("text/html", "unknown-route", HttpStatusCode.NotFound)]
    [InlineData("application/xml", "unknown-route", HttpStatusCode.NotFound)]
    [InlineData("text/html", "unsupported-media-type", HttpStatusCode.UnsupportedMediaType)]
    [InlineData("application/xml", "unsupported-media-type", HttpStatusCode.UnsupportedMediaType)]
    public async Task FrameworkStatusCodeWithNonJsonAcceptHeader_ReturnsProblemDetails(
        string accept,
        string scenario,
        HttpStatusCode expectedStatus)
    {
        using var client = CreateClient(scenario == "missing-identity" ? null : NorthEditor);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));

        var response = scenario switch
        {
            "missing-identity" => await client.GetAsync("/api/me", CancellationToken),
            "unknown-route" => await client.GetAsync("/api/unknown", CancellationToken),
            _ => await client.PostAsync(
                "/api/submissions",
                new StringContent("countryCode=NRL", Encoding.UTF8, "text/plain"),
                CancellationToken),
        };

        var problem = await ReadProblemAsync(response, expectedStatus);
        Assert.False(string.IsNullOrEmpty(problem.Title));
    }

    [Fact]
    public async Task ApiResponses_AreNotCacheable()
    {
        using var client = CreateClient(NorthEditor);

        var success = await client.GetAsync("/api/me", CancellationToken);
        var handledError = await client.GetAsync($"/api/submissions/{Guid.CreateVersion7()}", CancellationToken);
        var frameworkError = await CreateClient().GetAsync("/api/me", CancellationToken);

        foreach (var response in new[] { success, handledError, frameworkError })
        {
            Assert.True(response.Headers.CacheControl?.NoStore, $"{response.StatusCode} response is cacheable.");
        }
    }

    [Fact]
    public async Task SuccessWithUnsupportedAcceptHeader_ReturnsJson()
    {
        using var client = CreateClient(NorthEditor);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));

        var response = await client.GetAsync("/api/me", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    private Task<HttpResponseMessage> SendInvalidRequestAsync(
        string scenario,
        Guid draftId,
        Guid inReviewId,
        Guid snapshotId)
    {
        var client = CreateClient(scenario.StartsWith("comment", StringComparison.Ordinal) ? NorthReviewer : NorthEditor);
        var draftPath = $"/api/submissions/{draftId}";

        return scenario switch
        {
            "malformed-json" => client.PostAsync("/api/submissions", Json("{\"countryCode\":"), CancellationToken),
            "missing-body" => client.PostAsync("/api/submissions", null, CancellationToken),
            "unsupported-media-type" => client.PostAsync(
                "/api/submissions",
                new StringContent("countryCode=NRL", Encoding.UTF8, "text/plain"),
                CancellationToken),
            "invalid-guid-in-body" => client.PutAsync($"{draftPath}/reviewer", Json("{\"reviewerId\":\"not-a-guid\"}"), CancellationToken),
            "missing-required-id" => client.PutAsync($"{draftPath}/reviewer", Json("{}"), CancellationToken),
            "invalid-guid-in-route" => client.GetAsync("/api/submissions/not-a-guid", CancellationToken),
            "invalid-query-value" => client.GetAsync("/api/submissions?page=abc", CancellationToken),
            "comment-too-long" => client.PostAsJsonAsync(
                $"/api/submissions/{inReviewId}/return",
                new { snapshotId, comment = new string('x', 2001) },
                CancellationToken),
            "upload-as-json" => client.PutAsync($"{draftPath}/document", Json("{\"file\":\"x\"}"), CancellationToken),
            "upload-without-file" => client.PutAsync(
                $"{draftPath}/document",
                new MultipartFormDataContent { { new StringContent("value"), "other" } },
                CancellationToken),
            "upload-empty-file" => UploadAsync(client, draftId, []),
            "upload-too-large" => UploadAsync(client, draftId, [.. PdfContent(1), .. new byte[ApiFactory.MaxUploadBytes]]),
            "upload-wrong-signature" => UploadAsync(client, draftId, "MZ executable"u8.ToArray(), "framework.pdf"),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, null),
        };
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private sealed class FailingSubmissionQueries : ISubmissionQueries
    {
        public Task<SubmissionListResponse> ListAsync(
            IReadOnlyCollection<string> countryCodes,
            int page,
            int pageSize,
            CancellationToken cancellationToken) =>
            throw new InvalidOperationException(@"SELECT * FROM Submissions failed at C:\internal\country.db");
    }
}
