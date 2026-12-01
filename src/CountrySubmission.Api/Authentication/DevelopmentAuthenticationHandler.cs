using System.Security.Claims;
using System.Text.Encodings.Web;
using CountrySubmission.Application.Persistence;
using CountrySubmission.Domain.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace CountrySubmission.Api.Authentication;

internal sealed class DevelopmentAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IUserDirectory userDirectory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DevelopmentHeader";
    public const string HeaderName = "X-Dev-User";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var values))
        {
            return AuthenticateResult.NoResult();
        }

        var userName = values.Count == 1 ? values[0]?.Trim() : null;
        if (string.IsNullOrEmpty(userName) || userName.Length > User.MaxUserNameLength)
        {
            return AuthenticateResult.Fail($"The {HeaderName} header must contain exactly one user name.");
        }

        var user = await userDirectory.FindByUserNameAsync(userName, Context.RequestAborted);
        if (user is null)
        {
            return AuthenticateResult.Fail("Unknown development user.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
            ],
            SchemeName);

        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
