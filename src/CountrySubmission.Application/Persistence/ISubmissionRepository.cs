using CountrySubmission.Domain.Submissions;

namespace CountrySubmission.Application.Persistence;

public interface ISubmissionRepository
{
    Task<Submission?> GetAsync(Guid submissionId, CancellationToken cancellationToken);

    void Add(Submission submission);

    void AddDocumentContent(Guid contentId, byte[] content);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
