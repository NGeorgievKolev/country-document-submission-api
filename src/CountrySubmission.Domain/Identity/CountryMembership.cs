using CountrySubmission.Domain.Countries;

namespace CountrySubmission.Domain.Identity;

public sealed class CountryMembership
{
    public CountryMembership(Guid userId, string countryCode, CountryRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown country role.");
        }

        UserId = Guard.RequiredId(userId, nameof(userId));
        CountryCode = Country.NormalizeCode(countryCode);
        Role = role;
    }

    public Guid UserId { get; private set; }
    public string CountryCode { get; private set; }
    public CountryRole Role { get; private set; }
}
