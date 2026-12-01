using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.IntegrationTests.Http;

public sealed class AuthenticationSafetyTests : ApiTestBase
{
    [Fact]
    public void OnlyHealthAndOpenApiEndpoints_AllowAnonymousAccess()
    {
        var anonymousRoutes = GetRouteEndpoints()
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText)
            .Order(StringComparer.Ordinal);

        Assert.Equal(["/health", "/openapi/{documentName}.json"], anonymousRoutes);
    }

    [Fact]
    public async Task EveryApiEndpoint_WithoutIdentity_Returns401()
    {
        using var client = CreateClient();
        var apiEndpoints = GetRouteEndpoints()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true)
            .ToList();

        Assert.Equal(15, apiEndpoints.Count);
        foreach (var endpoint in apiEndpoints)
        {
            var method = endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods.Single();
            var path = endpoint.RoutePattern.RawText!
                .Replace("{id:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{snapshotId:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal);

            var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), CancellationToken);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} returned {response.StatusCode}.");
        }
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task NonLocalEnvironment_FailsAtStartup(string environment)
    {
        await using var factory = new ApiFactory(Database.ConnectionString, environment);

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("No authentication provider is configured", exception.Message, StringComparison.Ordinal);
    }

    private IEnumerable<RouteEndpoint> GetRouteEndpoints() =>
        Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
}
