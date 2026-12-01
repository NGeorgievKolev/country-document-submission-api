using System.Text.Json.Serialization;
using CountrySubmission.Api.Authentication;
using CountrySubmission.Api.Endpoints;
using CountrySubmission.Api.Errors;
using CountrySubmission.Api.OpenApi;
using CountrySubmission.Application;
using CountrySubmission.Application.Security;
using CountrySubmission.Application.Submissions.UploadDocument;
using CountrySubmission.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddDevelopmentAuthentication();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<DevelopmentAuthenticationDocumentTransformer>());
builder.Services.AddHealthChecks();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

var uploadSettings = builder.Configuration.GetSection("DocumentUpload").Get<DocumentUploadSettings>()
    ?? new DocumentUploadSettings();
builder.Services.AddApplication(uploadSettings);
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("CountrySubmission")
        ?? throw new InvalidOperationException("Connection string 'CountrySubmission' is not configured."),
    builder.Environment.ContentRootPath);

var app = builder.Build();

app.Use((context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });
    }

    return next(context);
});

app.UseExceptionHandler();
app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync();
}

if (app.Environment.IsLocalEnvironment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Country Submission API v1");
        options.EnablePersistAuthorization();
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapUserEndpoints();
app.MapSubmissionEndpoints(uploadSettings);

await app.RunAsync();
