namespace CountrySubmission.Application.Persistence;

public interface IDocumentContentReader
{
    Task<byte[]?> GetContentAsync(Guid contentId, CancellationToken cancellationToken);
}
