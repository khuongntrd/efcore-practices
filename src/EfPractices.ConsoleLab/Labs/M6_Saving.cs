namespace EfPractices.ConsoleLab.Labs;

using EfPractices.ConsoleLab.Infrastructure;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;

// ───────────────────────── Practice 36 ─────────────────────────
[Lab(36, "Change tracker: entity states & disconnected entities")]
public class Lab36 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using (var db = rt.CreateContext())
        {
            var tag = new Tag { Name = "new-tag" };
            Out.Line($"new object                -> {db.Entry(tag).State}");
            db.Add(tag); Out.Line($"after Add                 -> {db.Entry(tag).State}");
            await db.SaveChangesAsync(); Out.Line($"after SaveChanges         -> {db.Entry(tag).State}");
            tag.Name = "renamed"; db.ChangeTracker.DetectChanges(); Out.Line($"after property change     -> {db.Entry(tag).State}");
            db.Remove(tag); Out.Line($"after Remove              -> {db.Entry(tag).State}");

            Out.Step("ChangeTracker.DebugView shows everything EF is tracking");
            Out.Sql(db.ChangeTracker.DebugView.LongView);
        }

        Out.Step("Disconnected update (typical web API): the entity came from JSON, not from this context");
        var dto = new Tag { Id = 3, Name = "beginner-friendly" };
        await using (var db = rt.CreateContext(logSql: true))
        {
            db.Update(dto);                 // marks ALL properties modified -> UPDATE every column
            await db.SaveChangesAsync();
        }
        await using (var db = rt.CreateContext(logSql: true))
        {
            db.Attach(dto);                 // Unchanged
            dto.Name = "beginner";          // only this property becomes Modified
            await db.SaveChangesAsync();
        }
        Out.Note("Safest pattern for APIs: load the entity, copy allowed fields from the DTO, SaveChanges (gets concurrency + validation).");
    }
}

// ───────────────────────── Practice 37 ─────────────────────────
[Lab(37, "Transactions & savepoints")]
public class Lab37 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: false);
        var hobbit = await db.Books.SingleAsync(b => b.Title == "The Hobbit");
        var cleanArch = await db.Books.SingleAsync(b => b.Title == "Clean Architecture"); // stock = 0

        Out.Step("Each SaveChanges is already atomic. Use an explicit transaction to group SEVERAL SaveChanges.");
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            try
            {
                var order = new Order { CustomerEmail = "a@example.com", Lines = [new OrderLine { BookId = hobbit.Id, Quantity = 2, UnitPrice = hobbit.Price }] };
                db.Orders.Add(order);
                await db.SaveChangesAsync();

                cleanArch.Stock -= 1;              // violates CHECK (Stock >= 0)
                await db.SaveChangesAsync();

                await tx.CommitAsync();
            }
            catch (DbUpdateException ex)
            {
                Out.Line($"Failed: {ex.InnerException?.Message}");
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
            }
        }
        Out.Line($"Orders after rollback = {await db.Orders.CountAsync()}  (the first SaveChanges was undone too)");

        Out.Step("Savepoint: undo part of the work, keep the rest");
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            db.Tags.Add(new Tag { Name = "keep-me" });
            await db.SaveChangesAsync();
            await tx.CreateSavepointAsync("BeforeRisky");
            db.Tags.Add(new Tag { Name = "drop-me" });
            await db.SaveChangesAsync();
            await tx.RollbackToSavepointAsync("BeforeRisky");
            await tx.CommitAsync();
        }
        db.ChangeTracker.Clear();
        Out.Table(await db.Tags.Where(t => t.Name.EndsWith("-me")).Select(t => t.Name).ToListAsync());
        Out.Note("With EnableRetryOnFailure (SQL Server) wrap transactions in db.Database.CreateExecutionStrategy().ExecuteAsync(...).");
    }
}

// ───────────────────────── Practice 38 ─────────────────────────
[Lab(38, "Optimistic concurrency: tokens & DbUpdateConcurrencyException")]
public class Lab38 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var alice = rt.CreateContext();
        await using var bob = rt.CreateContext(logSql: true);

        var a = await alice.Books.SingleAsync(b => b.Title == "Clean Code");
        var b = await bob.Books.SingleAsync(b => b.Title == "Clean Code");

        a.Price = 30m; await alice.SaveChangesAsync();
        Out.Line("Alice saved price=30 (Version changed)");

        b.Stock = 99;
        try
        {
            await bob.SaveChangesAsync();   // UPDATE ... WHERE Id = @id AND Version = @originalVersion -> 0 rows
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Out.Line("Bob got DbUpdateConcurrencyException");
            var entry = ex.Entries.Single();
            var dbValues = await entry.GetDatabaseValuesAsync();
            Out.Line($"Database now has price={dbValues!["Price"]}, Bob has price={entry.CurrentValues["Price"]}");

            // Strategy "merge / client wins for my fields": refresh original values, keep Bob's change, retry.
            entry.OriginalValues.SetValues(dbValues);
            entry.CurrentValues["Price"] = dbValues["Price"];   // don't overwrite Alice's price
            await bob.SaveChangesAsync();
            Out.Line("Bob retried and saved stock=99 without losing Alice's price");
        }

        await using var check = rt.CreateContext();
        var final = await check.Books.SingleAsync(x => x.Title == "Clean Code");
        Out.Line($"Final: price={final.Price} stock={final.Stock}");
        Out.Note("Web UI: put Version in a hidden field; on conflict show 'someone else edited this' (see Books/Edit page).");
    }
}

// ───────────────────────── Practice 39 ─────────────────────────
[Lab(39, "SaveChanges interceptors: timestamps, soft delete, current user")]
public class Lab39 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using var db = rt.CreateContext(logSql: true);
        var author = new Author { Name = "Ada Lovelace" };
        db.Authors.Add(author);
        await db.SaveChangesAsync();
        Out.Line($"CreatedAtUtc={author.CreatedAtUtc:O} UpdatedAtUtc={author.UpdatedAtUtc?.ToString("O") ?? "null"}");

        author.Bio = "First programmer.";
        await db.SaveChangesAsync();
        Out.Line($"UpdatedAtUtc={author.UpdatedAtUtc:O}");
        Out.Note("No business code set these. See src/EfPractices.Data/Interceptors/AuditableEntityInterceptor.cs.");
        Out.Note("Interceptors are registered per DbContext options: options.AddInterceptors(...). Other kinds: DbCommandInterceptor, DbConnectionInterceptor, IMaterializationInterceptor.");
    }
}

// ───────────────────────── Practice 40 ─────────────────────────
[Lab(40, "Audit trail from the ChangeTracker")]
public class Lab40 : ILab
{
    public async Task RunAsync(LabRuntime rt)
    {
        await using (var db = rt.CreateContext())
        {
            var hobbit = await db.Books.SingleAsync(b => b.Title == "The Hobbit");
            hobbit.Price = 11.49m;
            hobbit.Stock = 10;
            db.Tags.Add(new Tag { Name = "audited" });
            await db.SaveChangesAsync();
        }

        await using (var db = rt.CreateContext())
        {
            var logs = await db.AuditLogs.OrderByDescending(l => l.Id).Take(3).ToListAsync();
            foreach (var l in logs) Out.Line($"{l.TimestampUtc:HH:mm:ss} {l.UserName} {l.Action,-8} {l.EntityName} {l.KeyValues} {l.Changes}");
        }
        Out.Note("Rows seeded by `dotnet ef database update` are NOT audited (the design-time factory adds no interceptors); rows seeded here are, because LabRuntime adds them.");
    }
}
