using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Submissions;
using Microsoft.EntityFrameworkCore;

namespace CountrySubmission.Infrastructure.Persistence;

public sealed class SubmissionQueries(CountrySubmissionDbContext dbContext) : ISubmissionQueries
{
    public async Task<SubmissionListResponse> ListAsync(
        IReadOnlyCollection<string> countryCodes,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var accessibleSubmissions = dbContext.Submissions
            .AsNoTracking()
            .Where(s => countryCodes.Contains(s.CountryCode));

        var totalCount = await accessibleSubmissions.CountAsync(cancellationToken);
        var items = await accessibleSubmissions
            .OrderByDescending(s => s.CreatedAtUtc)
            .ThenBy(s => s.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SubmissionSummaryResponse(
                s.Id,
                s.CountryCode,
                s.Title,
                s.Status,
                s.AssignedReviewerId,
                s.CreatedAtUtc,
                s.Version))
            .ToListAsync(cancellationToken);

        return new SubmissionListResponse(items, page, pageSize, totalCount);
    }
}
