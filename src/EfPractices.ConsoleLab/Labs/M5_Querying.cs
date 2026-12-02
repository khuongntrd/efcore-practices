namespace EfPractices.ConsoleLab.Labs;

using System.Diagnostics;
using EfPractices.ConsoleLab.Infrastructure;
using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;

// ───────────────────────── Practice 30 ─────────────────────────
public class LzAuthor { public int Id { get; set; } public string Name { get; set; } = ""; public virtual List<LzBook> Books { get; set; } = []; }
public class LzBook { public int Id { get; set; } public string Title { get; set; } = ""; public int LzAuthorId { get; set; } public virtual LzAuthor Author { get; set; } = null!; }
public class LazyContext(DbContextOptions<LazyContext> o) : DbContext(o)
{
    public DbSet<LzAuthor> Authors => Set<LzAuthor>();
    public DbSet<LzBook> Books => Set<LzBook>();
}

[Lab(30, "Loading related data: eager, explicit, lazy, split queries")]
public class Lab30 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using (var db = rt.CreateContext(logSql: true))
        {
            Out.Step("Eager: Include / ThenInclude (one query with JOINs)");
            var authors = await db.Authors.Include(a => a.Books).ThenInclude(b => b.Reviews).ToListAsync();
            Out.Table(authors.Select(a => $"{a.Name}: {a.Books.Count} books, {a.Books.Sum(b => b.Reviews.Count)} reviews"));

            Out.Step("Filtered include (Price < 15) in the SAME context: gotcha!");
            var tracked = await db.Authors.Include(a => a.Books.Where(b => b.Price < 15)).ToListAsync();
            Out.Table(tracked.Select(a => $"{a.Name}: {string.Join(", ", a.Books.Select(b => b.Title))}"));
            Out.Note("Expensive books still appear: they were already tracked and EF 'fixes up' navigations.");

            Out.Step("Filtered include with AsNoTracking (or a fresh context): correct result");
            var cheap = await db.Authors.AsNoTracking().Include(a => a.Books.Where(b => b.Price < 15)).ToListAsync();
            Out.Table(cheap.Select(a => $"{a.Name}: {string.Join(", ", a.Books.Select(b => b.Title))}"));

            Out.Step("AsSplitQuery: one SQL per collection, avoids the 'cartesian explosion'");
            _ = await db.Books.Include(b => b.Tags).Include(b => b.Reviews).AsSplitQuery().ToListAsync();
        }

        await using (var db = rt.CreateContext(logSql: true))
        {
            Out.Step("Explicit: load a navigation later, on demand");
            var hobbit = await db.Books.SingleAsync(b => b.Title == "The Hobbit");
            await db.Entry(hobbit).Collection(b => b.Reviews).LoadAsync();
            await db.Entry(hobbit).Reference(b => b.Author).LoadAsync();
            Out.Line($"{hobbit.Title} by {hobbit.Author.Name}: {hobbit.Reviews.Count} reviews");
        }

        Out.Step("Lazy loading with proxies (virtual navigations + UseLazyLoadingProxies)");
        var conn = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var options = new DbContextOptionsBuilder<LazyContext>().UseSqlite(conn).UseLazyLoadingProxies()
            .LogTo(Out.Sql, [Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted]).Options;
        await using (var db = new LazyContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            db.Authors.Add(new LzAuthor { Name = "A", Books = [new LzBook { Title = "B1" }, new LzBook { Title = "B2" }] });
            await db.SaveChangesAsync();
        }
        await using (var db = new LazyContext(options))
        {
            foreach (var a in await db.Authors.ToListAsync())
                Out.Line($"{a.Name} has {a.Books.Count} books   <- touching .Books fired a query");
        }
        Out.Note("Lazy loading is convenient but causes N+1 queries in loops. Prefer projections or Include.");
    }
}

// ───────────────────────── Practice 31 ─────────────────────────
[Lab(31, "Tracking vs AsNoTracking vs identity resolution")]
public class Lab31 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext();

        _ = await db.Books.ToListAsync();
        Out.Line($"Tracking query        -> tracked entries: {db.ChangeTracker.Entries().Count()}");
        db.ChangeTracker.Clear();

        _ = await db.Books.AsNoTracking().ToListAsync();
        Out.Line($"AsNoTracking          -> tracked entries: {db.ChangeTracker.Entries().Count()}");

        var noId = await db.Books.AsNoTracking().Include(b => b.Author).ToListAsync();
        var withId = await db.Books.AsNoTrackingWithIdentityResolution().Include(b => b.Author).ToListAsync();
        Out.Line($"Distinct Author objects (NoTracking)                    = {noId.Select(b => b.Author).Distinct().Count()}");
        Out.Line($"Distinct Author objects (NoTrackingWithIdentityResolution) = {withId.Select(b => b.Author).Distinct().Count()}");
        Out.Note("Read-only pages/APIs: AsNoTracking (faster, less memory). Can set globally: UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking).");
    }
}

// ───────────────────────── Practice 32 ─────────────────────────
[Lab(32, "Raw SQL safely: FromSql, SqlQuery, ExecuteSql")]
public class Lab32 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);
        var maxPrice = 20m;
        var evilInput = "x' OR '1'='1";

        Out.Step("FromSql with interpolation => parameters (safe), and you can keep composing LINQ");
        var books = await db.Books.FromSql($"SELECT * FROM \"Books\" WHERE \"Price\" < {maxPrice}")
            .Where(b => b.Stock > 0).OrderBy(b => b.Title).ToListAsync();
        Out.Table(books.Select(b => b.Title));

        Out.Step("Injection attempt is just a harmless parameter value:");
        Out.Line($"matches = {(await db.Books.FromSql($"SELECT * FROM \"Books\" WHERE \"Title\" = {evilInput}").CountAsync())}");

        Out.Step("SqlQuery<T>: unmapped/scalar types");
        var total = await db.Database.SqlQuery<decimal>($"SELECT SUM(\"Price\" * \"Stock\") AS \"Value\" FROM \"Books\"").SingleAsync();
        Out.Line($"Inventory value = {total}");

        Out.Step("ExecuteSql: commands that return no rows");
        var affected = await db.Database.ExecuteSqlAsync($"UPDATE \"Books\" SET \"Stock\" = \"Stock\" + 1 WHERE \"Stock\" = 0");
        Out.Line($"rows affected = {affected}");

        Out.Note("NEVER: FromSqlRaw(\"... WHERE Title = '\" + input + \"'\"). Use FromSql($\"...{input}\") or FromSqlRaw(sql, new SqliteParameter(...)).");
    }
}

// ───────────────────────── Practice 33 ─────────────────────────
[Lab(33, "Bulk operations: ExecuteUpdate / ExecuteDelete")]
public class Lab33 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);

        Out.Step("Raise all Programming book prices by 10% in ONE statement, no entities loaded");
        var updated = await db.Books.Where(b => b.Genre == Genre.Programming)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Price, b => b.Price * 1.10m)
                                      .SetProperty(b => b.UpdatedAtUtc, DateTime.UtcNow));
        Out.Line($"updated {updated} rows");

        Out.Step("Delete low ratings in ONE statement");
        var deleted = await db.Reviews.Where(r => r.Rating < 4).ExecuteDeleteAsync();
        Out.Line($"deleted {deleted} rows");

        Out.Note("Bypasses the change tracker AND SaveChanges interceptors: no audit log, no soft delete, no concurrency check.");
        Out.Note("ExecuteDelete on Books would PHYSICALLY delete. Use ExecuteUpdate(IsDeleted = true) for soft delete.");
    }
}

// ───────────────────────── Practice 34 ─────────────────────────
[Lab(34, "Global query filters: soft delete (named filters, EF 10)")]
public class Lab34 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);
        var sapiens = await db.Books.SingleAsync(b => b.Title == "Sapiens");
        db.Books.Remove(sapiens);              // interceptor turns this into IsDeleted = true
        await db.SaveChangesAsync();

        Out.Step("Normal query: deleted book is hidden (WHERE NOT IsDeleted added automatically)");
        Out.Line($"Books visible = {await db.Books.CountAsync()}");

        Out.Step("IgnoreQueryFilters([\"SoftDelete\"]) for an admin 'recycle bin'");
        var bin = await db.Books.IgnoreQueryFilters([QueryFilters.SoftDelete]).Where(b => b.IsDeleted).Select(b => b.Title).ToListAsync();
        Out.Table(bin);
        Out.Note("Multi-tenancy uses the same tool: HasQueryFilter(\"Tenant\", e => e.TenantId == _tenantId) with a context field.");
    }
}

// ───────────────────────── Practice 35 ─────────────────────────
[Lab(35, "Performance: compiled queries, projections, AsNoTracking")]
public class Lab35 : ILab
{
    private static readonly Func<AppDbContext, string, Task<Book?>> ByIsbn =
        EF.CompileAsyncQuery((AppDbContext db, string isbn) => db.Books.AsNoTracking().FirstOrDefault(b => b.Isbn == isbn));

    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(interceptors: false);
        const int n = 2000;

        var sw = Stopwatch.StartNew();
        for (var i = 0; i < n; i++) _ = await db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Isbn == "9780132350884");
        Out.Line($"regular LINQ   x{n}: {sw.ElapsedMilliseconds} ms");

        sw.Restart();
        for (var i = 0; i < n; i++) _ = await ByIsbn(db, "9780132350884");
        Out.Line($"compiled query x{n}: {sw.ElapsedMilliseconds} ms");

        Out.Note("EF already caches query plans; compiled queries skip the cache lookup. Measure before you optimize!");
        Out.Note("Bigger wins usually: Select only needed columns, AsNoTracking, indexes, avoid N+1, paging, DbContext pooling.");
    }
}
