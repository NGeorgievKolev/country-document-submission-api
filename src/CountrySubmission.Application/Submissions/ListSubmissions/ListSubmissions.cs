using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;

namespace CountrySubmission.Application.Submissions.ListSubmissions;

public sealed record ListSubmissionsQuery(int Page = 1, int PageSize = ListSubmissionsQuery.DefaultPageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class ListSubmissionsHandler(ISubmissionQueries queries, CountryAuthorization authorization)
{
    public async Task<SubmissionListResponse> HandleAsync(ListSubmissionsQuery query, CancellationToken cancellationToken)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > ListSubmissionsQuery.MaxPageSize)
        {
            throw new RequestValidationException(
                $"Page must be at least 1 and page size must be between 1 and {ListSubmissionsQuery.MaxPageSize}.");
        }

        if ((long)(query.Page - 1) * query.PageSize > int.MaxValue)
        {
            throw new RequestValidationException("The requested page is out of range.");
        }

        var memberships = await authorization.GetMembershipsAsync(cancellationToken);
        if (memberships.Count == 0)
        {
            return new SubmissionListResponse([], query.Page, query.PageSize, 0);
        }

        var countryCodes = memberships.Select(m => m.CountryCode).ToList();
        return await queries.ListAsync(countryCodes, query.Page, query.PageSize, cancellationToken);
    }
}
