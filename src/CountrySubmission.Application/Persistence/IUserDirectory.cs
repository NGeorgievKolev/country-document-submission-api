using CountrySubmission.Domain.Identity;

namespace CountrySubmission.Application.Persistence;

public interface IUserDirectory
{
    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<User?> FindByUserNameAsync(string userName, CancellationToken cancellationToken);

    Task<IReadOnlyList<CountryMembership>> GetMembershipsAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> GetUsersInRoleAsync(string countryCode, CountryRole role, CancellationToken cancellationToken);
}
