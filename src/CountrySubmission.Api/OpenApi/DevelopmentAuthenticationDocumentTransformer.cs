using CountrySubmission.Api.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CountrySubmission.Api.OpenApi;

internal sealed class DevelopmentAuthenticationDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeId = "DevUser";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = "Country Document Submission API";
        document.Info.Description =
            "Two-step country document workflow. Use **Authorize** and enter a fictional seeded user name, for example " +
            "`north.editor1`, `north.editor2`, `north.reviewer1`, `north.reviewer2`, `south.editor`, `south.reviewer`, " +
            "`dual.role` or `no.access`. Development authentication only; it provides no identity assurance.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeId] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = DevelopmentAuthenticationHandler.HeaderName,
            Description = "Fictional seeded user name. Roles and countries are resolved on the server.",
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeId, document)] = [],
        });

        return Task.CompletedTask;
    }
}
