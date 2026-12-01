using CountrySubmission.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CountrySubmission.IntegrationTests.Persistence;

public sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"country-submission-test-{Guid.NewGuid():N}.db");

    public string ConnectionString => new SqliteConnectionStringBuilder { DataSource = _path, Pooling = false }.ToString();

    public static async Task<SqliteTestDatabase> CreateAsync(CancellationToken cancellationToken)
    {
        var database = new SqliteTestDatabase();
        await using var dbContext = database.CreateDbContext();
        await dbContext.Database.MigrateAsync(cancellationToken);
        return database;
    }

    public CountrySubmissionDbContext CreateDbContext(Action<string>? logSql = null)
    {
        var options = new DbContextOptionsBuilder<CountrySubmissionDbContext>().UseSqlite(ConnectionString);
        if (logSql is not null)
        {
            options.LogTo(logSql, [RelationalEventId.CommandExecuted]);
        }

        return new CountrySubmissionDbContext(options.Options);
    }

    public ValueTask DisposeAsync()
    {
        File.Delete(_path);
        return ValueTask.CompletedTask;
    }
}
