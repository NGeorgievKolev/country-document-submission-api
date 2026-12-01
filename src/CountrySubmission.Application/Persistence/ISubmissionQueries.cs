using CountrySubmission.Application.Submissions;

namespace CountrySubmission.Application.Persistence;

public interface ISubmissionQueries
{
    Task<SubmissionListResponse> ListAsync(
        IReadOnlyCollection<string> countryCodes,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
