namespace EfPractices.Tests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

/// <summary>Practice 44: boots the real web app (real DI, real middleware) against throwaway SQLite files.</summary>
public sealed class WebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dir = Directory.CreateTempSubdirectory("efpractices-tests-").FullName;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");   // dev seed admin + dev JWT key + migrate on startup
        builder.UseSetting("ConnectionStrings:Bookstore", $"Data Source={Path.Combine(_dir, "bookstore.db")}");
        builder.UseSetting("ConnectionStrings:Auth", $"Data Source={Path.Combine(_dir, "auth.db")}");
        builder.UseSetting("Database:MigrateOnStartup", "true");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }
}
