using CountrySubmission.Application.Errors;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Application.Security;
using CountrySubmission.Domain.Identity;

namespace CountrySubmission.Application.Users.GetCurrentUser;

public sealed record CountryMembershipResponse(string CountryCode, CountryRole Role);

public sealed record CurrentUserResponse(
    Guid Id,
    string UserName,
    string DisplayName,
    IReadOnlyList<CountryMembershipResponse> Memberships);

public sealed class GetCurrentUserHandler(IUserDirectory users, CountryAuthorization authorization)
{
    public async Task<CurrentUserResponse> HandleAsync(CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(authorization.CurrentUserId, cancellationToken)
            ?? throw new AuthenticationRequiredException();
        var memberships = await authorization.GetMembershipsAsync(cancellationToken);

        return new CurrentUserResponse(
            user.Id,
            user.UserName,
            user.DisplayName,
            memberships
                .OrderBy(m => m.CountryCode, StringComparer.Ordinal)
                .Select(m => new CountryMembershipResponse(m.CountryCode, m.Role))
                .ToList());
    }
}
