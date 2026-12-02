namespace EfPractices.Data;

using EfPractices.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>
/// Practice 21/24/41: one place that decides provider, connection string and migrations assembly.
/// appsettings.json:
///   "Database": { "Provider": "Sqlite" | "SqlServer" },
///   "ConnectionStrings": { "Bookstore": "..." }
/// </summary>
public static class DataServiceCollectionExtensions
{
    public const string SqliteMigrationsAssembly = "EfPractices.Migrations.Sqlite";
    public const string SqlServerMigrationsAssembly = "EfPractices.Migrations.SqlServer";

    public static IServiceCollection AddAppData(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ICurrentUser, SystemUser>();
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<AuditTrailInterceptor>();

        var provider = configuration["Database:Provider"] ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("Bookstore")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:Bookstore");

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            Configure(options, provider, connectionString);
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<AuditTrailInterceptor>());
        });

        return services;
    }

    /// <summary>
    /// Makes a relative SQLite "Data Source=bookstore.db" relative to <paramref name="baseDirectory"/>
    /// (the web app's content root) instead of whatever the current directory happens to be.
    /// `dotnet run --project ...` and `dotnet ef ...` start in different directories!
    /// </summary>
    public static string ResolveSqlitePath(string connectionString, string baseDirectory)
    {
        var csb = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString);
        if (csb.DataSource is { Length: > 0 } ds && ds != ":memory:" && !Path.IsPathRooted(ds) && csb.Mode != Microsoft.Data.Sqlite.SqliteOpenMode.Memory)
            csb.DataSource = Path.Combine(baseDirectory, ds);
        return csb.ToString();
    }

    /// <summary>Shared by DI, the design-time factories and the console lab.</summary>
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string provider, string connectionString)
    {
        switch (provider)
        {
            case "Sqlite":
                options.UseSqlite(connectionString, sqlite => sqlite.MigrationsAssembly(SqliteMigrationsAssembly));
                break;
            case "SqlServer":
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(SqlServerMigrationsAssembly);
                    sql.EnableRetryOnFailure(maxRetryCount: 5);   // Practice 45: transient fault handling
                });
                break;
            default:
                throw new NotSupportedException($"Unknown Database:Provider '{provider}'. Use Sqlite or SqlServer.");
        }

        // Practice 20: runs during Migrate()/EnsureCreated() (also `dotnet ef database update`).
        options.UseSeeding(BookstoreSeeder.Seed)
               .UseAsyncSeeding(BookstoreSeeder.SeedAsync);
        return options;
    }
}
