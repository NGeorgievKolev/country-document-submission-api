namespace CountrySubmission.Application.Security;

public interface ICurrentUser
{
    Guid? UserId { get; }
}
