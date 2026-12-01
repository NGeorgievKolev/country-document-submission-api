using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CountrySubmission.Application.Submissions;
using CountrySubmission.Infrastructure.Persistence;
using CountrySubmission.IntegrationTests.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class ApiFactory(string connectionString, string environment = "Testing") : WebApplicationFactory<Program>
{
    public const long MaxUploadBytes = 8192;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:CountrySubmission", connectionString);
        builder.UseSetting("DocumentUpload:MaxSizeBytes", MaxUploadBytes.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
    }
}

public abstract class ApiTestBase : IAsyncLifetime
{
    protected const string NorthEditor = "north.editor1";
    protected const string SecondNorthEditor = "north.editor2";
    protected const string NorthReviewer = "north.reviewer1";
    protected const string OtherNorthReviewer = "north.reviewer2";
    protected const string SouthEditor = "south.editor";
    protected const string SouthReviewer = "south.reviewer";
    protected const string DualRole = "dual.role";
    protected const string NoAccess = "no.access";

    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private SqliteTestDatabase? _database;
    private ApiFactory? _factory;

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected SqliteTestDatabase Database =>
        _database ?? throw new InvalidOperationException("The test database has not been initialized.");

    protected ApiFactory Factory =>
        _factory ?? throw new InvalidOperationException("The API factory has not been initialized.");

    public async ValueTask InitializeAsync()
    {
        _database = await SqliteTestDatabase.CreateAsync(CancellationToken);
        _factory = new ApiFactory(_database.ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    protected HttpClient CreateClient(string? userName = null, Action<IServiceCollection>? replaceServices = null)
    {
        var factory = replaceServices is null
            ? Factory
            : Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(replaceServices));

        var client = factory.CreateClient();
        if (userName is not null)
        {
            client.DefaultRequestHeaders.Add("X-Dev-User", userName);
        }

        return client;
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, CancellationToken)
            ?? throw new InvalidOperationException("The response body was empty.");
    }

    protected static async Task<ProblemDetails> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadAsync<ProblemDetails>(response, expectedStatus);
        Assert.Equal((int)expectedStatus, problem.Status);
        return problem;
    }

    protected static async Task<SubmissionResponse> CreateSubmissionAsync(HttpClient client, string countryCode = SeedData.Northland)
    {
        var response = await client.PostAsJsonAsync(
            "/api/submissions",
            new { countryCode, title = "Country Partnership Framework" },
            CancellationToken);
        return await ReadAsync<SubmissionResponse>(response, HttpStatusCode.Created);
    }

    protected static Task<HttpResponseMessage> UploadAsync(
        HttpClient client,
        Guid submissionId,
        byte[] content,
        string fileName = "framework.pdf",
        string contentType = "application/pdf")
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        var form = new MultipartFormDataContent { { file, "file", fileName } };

        return client.PutAsync($"/api/submissions/{submissionId}/document", form, CancellationToken);
    }

    protected static byte[] PdfContent(int number) => "%PDF-1.7 fictional document "u8.ToArray().Append((byte)('0' + number)).ToArray();

    protected async Task<(Guid SubmissionId, Guid SnapshotId)> PrepareInReviewAsync()
    {
        using var editor = CreateClient(NorthEditor);
        var submission = await CreateSubmissionAsync(editor);
        await ReadAsync<SubmissionResponse>(await UploadAsync(editor, submission.Id, PdfContent(1)), HttpStatusCode.OK);
        await ReadAsync<SubmissionResponse>(
            await editor.PutAsJsonAsync(
                $"/api/submissions/{submission.Id}/reviewer",
                new { reviewerId = SeedData.NorthlandReviewer1Id },
                CancellationToken),
            HttpStatusCode.OK);
        var inReview = await ReadAsync<SubmissionResponse>(
            await editor.PostAsync($"/api/submissions/{submission.Id}/submit", null, CancellationToken),
            HttpStatusCode.OK);

        return (submission.Id, inReview.PendingReviewSnapshotId!.Value);
    }

    protected async Task<SubmissionResponse> GetAsEditorAsync(Guid submissionId)
    {
        using var editor = CreateClient(NorthEditor);
        return await ReadAsync<SubmissionResponse>(
            await editor.GetAsync($"/api/submissions/{submissionId}", CancellationToken),
            HttpStatusCode.OK);
    }

    protected async Task<int> CountDocumentContentsAsync()
    {
        await using var dbContext = Database.CreateDbContext();
        return await dbContext.DocumentContents.CountAsync(CancellationToken);
    }

    protected static Task<HttpResponseMessage> SendOperationAsync(
        HttpClient client,
        string operation,
        Guid submissionId,
        Guid snapshotId)
    {
        var path = $"/api/submissions/{submissionId}";
        return operation switch
        {
            "get" => client.GetAsync(path, CancellationToken),
            "history" => client.GetAsync($"{path}/history", CancellationToken),
            "snapshots" => client.GetAsync($"{path}/snapshots", CancellationToken),
            "download" => client.GetAsync($"{path}/snapshots/{snapshotId}/document", CancellationToken),
            "eligible-reviewers" => client.GetAsync($"{path}/eligible-reviewers", CancellationToken),
            "eligible-recipients" => client.GetAsync($"{path}/eligible-recipients", CancellationToken),
            "upload" => UploadAsync(client, submissionId, PdfContent(9)),
            "assign-reviewer" => client.PutAsJsonAsync(
                $"{path}/reviewer",
                new { reviewerId = SeedData.NorthlandReviewer2Id },
                CancellationToken),
            "submit" => client.PostAsync($"{path}/submit", null, CancellationToken),
            "approve" => client.PostAsJsonAsync($"{path}/approve", new { snapshotId }, CancellationToken),
            "return" => client.PostAsJsonAsync($"{path}/return", new { snapshotId, comment = "Rejected attempt." }, CancellationToken),
            "distribute" => client.PostAsJsonAsync(
                $"{path}/distribute",
                new { recipientId = SeedData.NorthlandFinanceRecipientId },
                CancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
        };
    }
}
