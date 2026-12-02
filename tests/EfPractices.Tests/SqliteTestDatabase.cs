namespace EfPractices.Tests;

using EfPractices.Data;
using EfPractices.Data.Interceptors;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Practice 44: a REAL relational database per test, in memory. Much closer to production than the
/// InMemory provider (which ignores constraints, transactions and SQL translation).
/// The connection must stay open: an in-memory SQLite DB lives exactly as long as its connection.
/// </summary>
public sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private SqliteTestDatabase() { }

    public static async Task<SqliteTestDatabase> CreateAsync(bool seed = true)
    {
        var db = new SqliteTestDatabase();
        await db._connection.OpenAsync();
        await using var ctx = db.CreateContext();
        await ctx.Database.MigrateAsync();                 // tests the migrations too, not just the model
        if (seed) await BookstoreSeeder.SeedAsync(ctx, false, CancellationToken.None);
        return db;
    }

    public AppDbContext CreateContext(string user = "test-user")
    {
        var currentUser = new FixedUser(user);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection, o => o.MigrationsAssembly(DataServiceCollectionExtensions.SqliteMigrationsAssembly))
            .AddInterceptors(
                new AuditableEntityInterceptor(currentUser, TimeProvider.System),
                new AuditTrailInterceptor(currentUser, TimeProvider.System))
            .Options;
        return new AppDbContext(options);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    private sealed class FixedUser(string name) : ICurrentUser { public string? UserName => name; }
}
