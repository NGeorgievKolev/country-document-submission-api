using CountrySubmission.Domain.Recipients;

namespace CountrySubmission.Application.Persistence;

public interface IRecipientDirectory
{
    Task<Recipient?> FindAsync(Guid recipientId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Recipient>> GetByCountryAsync(string countryCode, CancellationToken cancellationToken);
}
