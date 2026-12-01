using System.Net;
using System.Net.Http.Json;
using CountrySubmission.Application.Submissions;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class HttpConcurrencyTests : ApiTestBase
{
    [Fact]
    public async Task SimultaneousApproveAndReturn_ExactlyOneDecisionIsRecorded()
    {
        var (submissionId, snapshotId) = await PrepareInReviewAsync();
        using var first = CreateClient(NorthReviewer);
        using var second = CreateClient(NorthReviewer);

        var responses = await Task.WhenAll(
            first.PostAsJsonAsync($"/api/submissions/{submissionId}/approve", new { snapshotId }, CancellationToken),
            second.PostAsJsonAsync(
                $"/api/submissions/{submissionId}/return",
                new { snapshotId, comment = "Competing decision." },
                CancellationToken));

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Conflict],
            responses.Select(r => r.StatusCode).Order());

        var expectedStatus = responses[0].StatusCode == HttpStatusCode.OK ? SubmissionStatus.Approved : SubmissionStatus.Returned;
        var history = await ReadAsync<List<AuditEntryResponse>>(
            await CreateClient(NorthEditor).GetAsync($"/api/submissions/{submissionId}/history", CancellationToken),
            HttpStatusCode.OK);
        var decisions = history.Where(e => e.Action is AuditAction.Approved or AuditAction.ReturnedForRevision).ToList();
        var current = await GetAsEditorAsync(submissionId);

        Assert.Equal(expectedStatus, current.Status);
        Assert.Equal(expectedStatus, Assert.Single(decisions).ToStatus);
        Assert.Equal(history.Count, current.Version);
        Assert.Equal(1, current.LatestSnapshot?.Version);
    }
}
