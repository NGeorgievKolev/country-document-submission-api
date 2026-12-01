using CountrySubmission.Application.Persistence;
using CountrySubmission.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CountrySubmission.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        string contentRootPath)
    {
        var resolvedConnectionString = ResolveDataSource(connectionString, contentRootPath);

        services.AddDbContext<CountrySubmissionDbContext>(options => options.UseSqlite(resolvedConnectionString));
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<ISubmissionQueries, SubmissionQueries>();
        services.AddScoped<IDocumentContentReader, DocumentContentReader>();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IRecipientDirectory, RecipientDirectory>();

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CountrySubmissionDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    private static string ResolveDataSource(string connectionString, string contentRootPath)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (builder.DataSource != ":memory:" && !Path.IsPathRooted(builder.DataSource))
        {
            builder.DataSource = Path.Combine(contentRootPath, builder.DataSource);
        }

        return builder.ToString();
    }
}
