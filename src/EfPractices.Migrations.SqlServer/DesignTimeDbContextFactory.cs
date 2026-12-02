namespace EfPractices.Migrations.SqlServer;

using EfPractices.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>
/// Practice 24: the SAME AppDbContext, but SQL Server migrations (different SQL types, identity, etc.).
/// Start a server with `docker compose up -d sqlserver` (see docker-compose.yml) or pass your own connection.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = args.FirstOrDefault()
            ?? Environment.GetEnvironmentVariable("BOOKSTORE_SQLSERVER")
            ?? "Server=localhost,1433;Database=Bookstore;User Id=sa;Password=Your_strong_Passw0rd;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>();
        DataServiceCollectionExtensions.Configure(options, "SqlServer", connectionString);
        return new AppDbContext(options.Options);
    }
}
