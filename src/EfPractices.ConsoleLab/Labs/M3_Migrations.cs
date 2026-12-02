namespace EfPractices.ConsoleLab.Labs;

using EfPractices.ConsoleLab.Infrastructure;
using EfPractices.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

// Most migration practices are done with the CLI (see docs/03-migrations.md).
// These labs show the SAME operations through the runtime API, which is what the CLI calls internally.

[Lab(16, "Migration anatomy: list, applied, pending, history table")]
public class Lab16 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext();
        Out.Step("All migrations compiled into EfPractices.Migrations.Sqlite");
        Out.Table(db.Database.GetMigrations());
        Out.Step("Applied (rows in __EFMigrationsHistory)");
        Out.Table(await db.Database.GetAppliedMigrationsAsync());
        Out.Step("Pending");
        Out.Table(await db.Database.GetPendingMigrationsAsync());
        Out.Line($"Migrations assembly in use: {db.GetService<IMigrationsAssembly>().Assembly.GetName().Name}");
        Out.Note("Each migration = <timestamp>_<Name>.cs (Up/Down) + .Designer.cs (model at that point). AppDbContextModelSnapshot.cs = current model, used to diff the next migration.");
    }
}

[Lab(17, "Apply & roll back to a specific migration (IMigrator)")]
public class Lab17 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        // Own options WITHOUT UseSeeding: seeding an empty/rolled-back schema would fail.
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=migrations-lab.db", o => o.MigrationsAssembly(DataServiceCollectionExtensions.SqliteMigrationsAssembly))
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureDeletedAsync();
        var migrator = db.GetService<IMigrator>();
        var all = db.Database.GetMigrations().ToList();

        async Task ShowTables(string label)
        {
            var tables = await db.Database.SqlQuery<string>(
                $"SELECT name AS \"Value\" FROM sqlite_master WHERE type IN ('table','view') AND name NOT LIKE 'sqlite_%' ORDER BY name").ToListAsync();
            Out.Line($"{label,-28} applied=[{string.Join(", ", await db.Database.GetAppliedMigrationsAsync())}]");
            Out.Line($"{"",-28} objects=[{string.Join(", ", tables)}]");
        }

        Out.Step($"Migrate to the first migration only ({all[0]})   == dotnet ef database update InitialCreate");
        await migrator.MigrateAsync(all[0]);
        await ShowTables("after InitialCreate");

        Out.Step("Migrate to latest   == dotnet ef database update");
        await migrator.MigrateAsync();
        await ShowTables("after latest");

        Out.Step("Roll back one step: Down() of the last migration runs");
        await migrator.MigrateAsync(all[^2]);
        await ShowTables("after rollback");

        Out.Step("Migrate to \"0\": undo everything   == dotnet ef database update 0");
        await migrator.MigrateAsync(Migration.InitialDatabase);
        await ShowTables("after update 0");
    }
}

[Lab(18, "Detect model drift: HasPendingModelChanges")]
public class Lab18 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext();
        Out.Line($"Model differs from last migration snapshot? {db.Database.HasPendingModelChanges()}");
        Out.Line($"Database has migrations not applied yet?   {(await db.Database.GetPendingMigrationsAsync()).Any()}");
        Out.Note("Exercise: add a property to Tag, run this lab again -> True. Then `dotnet ef migrations add` or `migrations remove`.");
        Out.Note("CI uses: dotnet ef migrations has-pending-model-changes -p src/EfPractices.Migrations.Sqlite (exit code 1 = forgot a migration).");
    }
}

[Lab(19, "Custom migration: a SQL view mapped to a keyless entity")]
public class Lab19 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);
        var rows = await db.BookSummaries.OrderByDescending(s => s.AverageRating).ToListAsync();
        Out.Table(rows.Select(r => $"{r.Title,-28} {r.AuthorName,-18} reviews={r.ReviewCount} avg={r.AverageRating:0.0}"));
        Out.Note("The view was created by migrationBuilder.Sql(...) in AddBookSummaryView. EF only queries it.");
    }
}

[Lab(20, "Seeding: HasData vs UseSeeding/UseAsyncSeeding")]
public class Lab20 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext();
        Out.Step("Tags come from HasData (part of the InitialCreate migration)");
        Out.Table(await db.Tags.OrderBy(t => t.Id).Select(t => $"{t.Id} {t.Name}").ToListAsync());

        Out.Step("Authors/books come from UseAsyncSeeding. Run Migrate again: no duplicates (seeder is idempotent)");
        var before = await db.Books.CountAsync();
        await db.Database.MigrateAsync();
        Out.Line($"Books before={before} after={await db.Books.CountAsync()}");
        Out.Note("HasData: fixed keys, versioned with migrations. UseSeeding: any logic, environment specific, runs at Migrate/EnsureCreated.");
    }
}

[Lab(23, "Deployment scripts: SQL scripts from code (plain & idempotent)")]
public class Lab23 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        Out.Step("SQLite: plain script from InitialCreate to the end  == dotnet ef migrations script -p src/EfPractices.Migrations.Sqlite");
        await using (var db = rt.CreateContext())
        {
            var script = db.GetService<IMigrator>().GenerateScript();
            Out.Sql(Head(script, 15));
        }

        Out.Step("SQL Server: IDEMPOTENT script (safe to run on any version of the DB). No server needed to generate it.");
        var options = new DbContextOptionsBuilder<AppDbContext>();
        DataServiceCollectionExtensions.Configure(options, "SqlServer", "Server=unused;Database=unused");
        await using (var db = new AppDbContext(options.Options))
        {
            var script = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
            Out.Sql(Head(script, 25));
        }

        Out.Note("SQLite does not support idempotent scripts. On SQL Server/PostgreSQL each migration is wrapped in IF NOT EXISTS(history row).");
        Out.Note("Alternative: a bundle (self-contained exe): dotnet ef migrations bundle -p src/EfPractices.Migrations.Sqlite --self-contained");
    }

    private static string Head(string text, int lines) => string.Join('\n', text.Split('\n').Take(lines)) + "\n  ...";
}
