namespace CountrySubmission.Domain.Identity;

public sealed class User
{
    public const int MaxUserNameLength = 50;
    public const int MaxDisplayNameLength = 100;

    public User(Guid id, string userName, string displayName)
    {
        Id = Guard.RequiredId(id, nameof(id));
        UserName = Guard.RequiredText(userName, MaxUserNameLength, "User name").ToLowerInvariant();
        DisplayName = Guard.RequiredText(displayName, MaxDisplayNameLength, "Display name");
    }

    public Guid Id { get; private set; }
    public string UserName { get; private set; }
    public string DisplayName { get; private set; }
}
