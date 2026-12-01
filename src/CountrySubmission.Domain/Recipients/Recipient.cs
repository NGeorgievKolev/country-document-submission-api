using CountrySubmission.Domain.Countries;

namespace CountrySubmission.Domain.Recipients;

public sealed class Recipient
{
    public const int MaxNameLength = 100;
    public const int MaxOrganizationLength = 150;

    public Recipient(Guid id, string countryCode, string name, string organization)
    {
        Id = Guard.RequiredId(id, nameof(id));
        CountryCode = Country.NormalizeCode(countryCode);
        Name = Guard.RequiredText(name, MaxNameLength, "Recipient name");
        Organization = Guard.RequiredText(organization, MaxOrganizationLength, "Recipient organization");
    }

    public Guid Id { get; private set; }
    public string CountryCode { get; private set; }
    public string Name { get; private set; }
    public string Organization { get; private set; }
}
