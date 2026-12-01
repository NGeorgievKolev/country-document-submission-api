using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;
using CountrySubmission.Domain.Countries;
using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.Application.Submissions.CreateSubmission;

public sealed record CreateSubmissionCommand(string CountryCode, string Title);

public sealed class CreateSubmissionHandler(
    ISubmissionRepository submissions,
    CountryAuthorization authorization,
    TimeProvider timeProvider)
{
    public async Task<SubmissionResponse> HandleAsync(CreateSubmissionCommand command, CancellationToken cancellationToken)
    {
        var countryCode = Country.NormalizeCode(command.CountryCode);
        await authorization.EnsureCanCreateInAsync(countryCode, cancellationToken);

        var submission = Submission.Create(
            countryCode,
            command.Title,
            authorization.CurrentUserId,
            timeProvider.GetUtcNow().UtcDateTime);

        submissions.Add(submission);
        await submissions.SaveChangesAsync(cancellationToken);

        return submission.ToResponse();
    }
}
