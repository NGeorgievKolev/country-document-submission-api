using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace CountrySubmission.Api.Authentication;

internal static class AuthenticationSetup
{
    public const string TestingEnvironment = "Testing";

    public static bool IsLocalEnvironment(this IHostEnvironment environment) =>
        environment.IsDevelopment() || environment.IsEnvironment(TestingEnvironment);

    public static void AddDevelopmentAuthentication(this WebApplicationBuilder builder)
    {
        if (!builder.Environment.IsLocalEnvironment())
        {
            throw new InvalidOperationException(
                $"No authentication provider is configured for the '{builder.Environment.EnvironmentName}' environment. " +
                "Development header authentication is only allowed in Development and Testing.");
        }

        builder.Services
            .AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                DevelopmentAuthenticationHandler.SchemeName,
                configureOptions: null);

        builder.Services
            .AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }
}
