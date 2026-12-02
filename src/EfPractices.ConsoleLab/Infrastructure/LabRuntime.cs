namespace EfPractices.ConsoleLab.Infrastructure;

using EfPractices.Data;
using EfPractices.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

/// <summary>
/// Creates AppDbContext instances by hand (no DI) so each lab can decide whether to log SQL.
/// Practice 41 shows the DI way in the web app.
/// </summary>
public sealed class LabRuntime(string connectionString)
{
    public string ConnectionString { get; } = connectionString;

    public AppDbContext CreateContext(bool logSql = false, bool interceptors = true)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        DataServiceCollectionExtensions.Configure(options, "Sqlite", ConnectionString);

        if (interceptors)
        {
            var user = new SystemUser();
            options.AddInterceptors(
                new AuditableEntityInterceptor(user, TimeProvider.System),
                new AuditTrailInterceptor(user, TimeProvider.System));
        }

        if (logSql)
        {
            // Practice 05: only log executed SQL commands, at Information level.
            options.LogTo(Out.Sql, [RelationalEventId.CommandExecuted], LogLevel.Information)
                   .EnableSensitiveDataLogging();   // shows parameter values. NEVER in production.
        }

        return new AppDbContext(options.Options);
    }

    /// <summary>Drop + migrate + seed, so every lab starts from the same data.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();          // also runs UseAsyncSeeding (Practice 20)
    }
}
