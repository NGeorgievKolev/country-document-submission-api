using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CountrySubmission.Application.Submissions;
using CountrySubmission.Application.Users.GetCurrentUser;
using CountrySubmission.Domain.Identity;
using CountrySubmission.Domain.Submissions;
using CountrySubmission.Infrastructure.Persistence;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class ApiSmokeTests : ApiTestBase
{
    [Fact]
    public async Task Health_IsPublic()
    {
        var response = await CreateClient().GetAsync("/health", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ghost.user")]
    [InlineData("north.editor1,north.reviewer1")]
    public async Task ProtectedEndpoint_WithoutValidDevelopmentIdentity_Returns401(string? userName)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/submissions");
        if (userName is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Dev-User", userName);
        }

        var response = await client.SendAsync(request, CancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.Unauthorized);
        Assert.Contains("X-Dev-User", problem.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RepeatedDevelopmentIdentityHeader_Returns401()
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Add("X-Dev-User", [NorthEditor, NorthReviewer]);

        var response = await client.SendAsync(request, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ResolvesSeededIdentityAndServerSideRoles()
    {
        var response = await CreateClient("Dual.Role").GetAsync("/api/me", CancellationToken);

        var me = await ReadAsync<CurrentUserResponse>(response, HttpStatusCode.OK);
        Assert.Equal(SeedData.DualRoleUserId, me.Id);
        Assert.Equal(
            [(SeedData.Northland, CountryRole.Reviewer), (SeedData.Southmere, CountryRole.Editor)],
            me.Memberships.Select(m => (m.CountryCode, m.Role)));
    }

    [Fact]
    public async Task Create_Returns201WithLocationAndIgnoresClientSuppliedActor()
    {
        using var client = CreateClient(NorthEditor);

        var response = await client.PostAsJsonAsync(
            "/api/submissions",
            new { countryCode = "NRL", title = "Country Partnership Framework", createdBy = SeedData.NorthlandEditor2Id },
            CancellationToken);

        var created = await ReadAsync<SubmissionResponse>(response, HttpStatusCode.Created);
        Assert.Equal(SeedData.NorthlandEditor1Id, created.CreatedBy);
        Assert.Equal(SubmissionStatus.Draft, created.Status);
        Assert.Equal($"/api/submissions/{created.Id}", response.Headers.Location?.AbsolutePath, ignoreCase: true);

        var fetched = await ReadAsync<SubmissionResponse>(
            await client.GetAsync(response.Headers.Location, CancellationToken),
            HttpStatusCode.OK);
        Assert.Equal(created.Id, fetched.Id);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(CancellationToken));
        Assert.Equal("Draft", json.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Create_ByReviewer_Returns403()
    {
        var response = await CreateClient(NorthReviewer).PostAsJsonAsync(
            "/api/submissions",
            new { countryCode = "NRL", title = "Not allowed" },
            CancellationToken);

        await ReadProblemAsync(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CrossCountryAccess_Returns404WithoutResourceDetails()
    {
        var submission = await CreateSubmissionAsync(CreateClient(NorthEditor));

        var response = await CreateClient(SouthEditor).GetAsync($"/api/submissions/{submission.Id}", CancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Equal($"Submission '{submission.Id}' was not found.", problem.Detail);
    }

    [Fact]
    public async Task MultipartUpload_StoresDocumentAndSnapshotCanBeDownloaded()
    {
        using var editor = CreateClient(NorthEditor);
        var submission = await CreateSubmissionAsync(editor);

        var uploaded = await ReadAsync<SubmissionResponse>(
            await UploadAsync(editor, submission.Id, PdfContent(1), "partnership-framework.pdf"),
            HttpStatusCode.OK);
        await editor.PutAsJsonAsync(
            $"/api/submissions/{submission.Id}/reviewer",
            new { reviewerId = SeedData.NorthlandReviewer1Id },
            CancellationToken);
        var inReview = await ReadAsync<SubmissionResponse>(
            await editor.PostAsync($"/api/submissions/{submission.Id}/submit", null, CancellationToken),
            HttpStatusCode.OK);

        var download = await CreateClient(NorthReviewer).GetAsync(
            $"/api/submissions/{submission.Id}/snapshots/{inReview.PendingReviewSnapshotId}/document",
            CancellationToken);

        Assert.Equal("partnership-framework.pdf", uploaded.WorkingDocument?.FileName);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(PdfContent(1), await download.Content.ReadAsByteArrayAsync(CancellationToken));
        Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("partnership-framework.pdf", download.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(download.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task InvalidUpload_Returns400ProblemDetails()
    {
        using var editor = CreateClient(NorthEditor);
        var submission = await CreateSubmissionAsync(editor);

        var response = await UploadAsync(editor, submission.Id, "plain text"u8.ToArray(), "notes.txt", "text/plain");

        await ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task WorkflowConflict_Returns409ProblemDetails()
    {
        using var editor = CreateClient(NorthEditor);
        var submission = await CreateSubmissionAsync(editor);

        var response = await editor.PostAsync($"/api/submissions/{submission.Id}/submit", null, CancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.Conflict);
        Assert.Equal("Workflow conflict", problem.Title);
        Assert.Equal("A document must be uploaded before submitting for review.", problem.Detail);
    }

    [Fact]
    public async Task MissingSnapshotId_Returns400InsteadOfServerError()
    {
        var response = await CreateClient(NorthReviewer).PostAsJsonAsync(
            $"/api/submissions/{Guid.CreateVersion7()}/approve",
            new { comment = "No snapshot." },
            CancellationToken);

        await ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ExtremePageNumber_Returns400()
    {
        var response = await CreateClient(NorthEditor).GetAsync(
            $"/api/submissions?page={int.MaxValue}&pageSize=100",
            CancellationToken);

        await ReadProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task OpenApiDocumentAndSwaggerUi_AreAvailableWithDevelopmentUserScheme()
    {
        using var client = CreateClient();

        var swagger = await client.GetAsync("/swagger/index.html", CancellationToken);
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json", CancellationToken));

        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        var scheme = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("DevUser");
        Assert.Equal("apiKey", scheme.GetProperty("type").GetString());
        Assert.Equal("header", scheme.GetProperty("in").GetString());
        Assert.Equal("X-Dev-User", scheme.GetProperty("name").GetString());
        Assert.True(document.RootElement.GetProperty("security")[0].TryGetProperty("DevUser", out _));
        Assert.True(document.RootElement
            .GetProperty("paths")
            .GetProperty("/api/submissions/{id}/document")
            .GetProperty("put")
            .GetProperty("requestBody")
            .GetProperty("content")
            .TryGetProperty("multipart/form-data", out _));
    }
}
