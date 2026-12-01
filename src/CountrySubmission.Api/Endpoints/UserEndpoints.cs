using CountrySubmission.Application.Users.GetCurrentUser;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CountrySubmission.Api.Endpoints;

internal static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", GetCurrentUserAsync)
            .WithTags("Users")
            .WithName("GetCurrentUser")
            .WithSummary("Get the authenticated user and the country roles resolved on the server.");
    }

    private static async Task<Ok<CurrentUserResponse>> GetCurrentUserAsync(
        GetCurrentUserHandler handler,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await handler.HandleAsync(cancellationToken));
}
