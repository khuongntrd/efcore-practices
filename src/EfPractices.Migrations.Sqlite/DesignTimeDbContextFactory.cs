namespace EfPractices.Migrations.Sqlite;

using EfPractices.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>
/// Practice 22: used ONLY by the `dotnet ef` tools (migrations add, database update, ...).
/// Lets this class library be its own startup project:
///   dotnet ef migrations add AddSomething -p src/EfPractices.Migrations.Sqlite
/// The CLI runs with the STARTUP project folder as current directory, so the default below points at
/// the same file the web app uses: src/EfPractices.Web/bookstore.db.
/// Override the connection with:  dotnet ef database update -p ... -- "Data Source=other.db"
/// or the env var BOOKSTORE_SQLITE.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = args.FirstOrDefault()
            ?? Environment.GetEnvironmentVariable("BOOKSTORE_SQLITE")
            ?? "Data Source=../EfPractices.Web/bookstore.db";

        var options = new DbContextOptionsBuilder<AppDbContext>();
        DataServiceCollectionExtensions.Configure(options, "Sqlite", connectionString);
        return new AppDbContext(options.Options);
    }
}
