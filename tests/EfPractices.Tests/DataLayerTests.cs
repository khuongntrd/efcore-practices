namespace EfPractices.Tests;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;

public class DataLayerTests
{
    [Fact]
    public async Task Migrations_are_up_to_date_with_the_model()
    {
        await using var db = await SqliteTestDatabase.CreateAsync(seed: false);
        await using var ctx = db.CreateContext();

        Assert.False(ctx.Database.HasPendingModelChanges(), "Model changed without a migration: run `dotnet ef migrations add`.");
        Assert.Empty(await ctx.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Remove_is_a_soft_delete_hidden_by_the_query_filter()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using (var ctx = db.CreateContext())
        {
            var book = await ctx.Books.FirstAsync(b => b.Title == "Sapiens");
            ctx.Books.Remove(book);
            await ctx.SaveChangesAsync();
        }

        await using var check = db.CreateContext();
        Assert.False(await check.Books.AnyAsync(b => b.Title == "Sapiens"));
        var deleted = await check.Books.IgnoreQueryFilters([QueryFilters.SoftDelete]).SingleAsync(b => b.Title == "Sapiens");
        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAtUtc);
    }

    [Fact]
    public async Task Interceptors_fill_timestamps_shadow_property_and_audit_log()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using (var ctx = db.CreateContext(user: "alice"))
        {
            var book = await ctx.Books.FirstAsync(b => b.Title == "The Hobbit");
            book.Price = 99m;
            await ctx.SaveChangesAsync();
        }

        await using var check = db.CreateContext();
        var hobbit = await check.Books.SingleAsync(b => b.Title == "The Hobbit");
        Assert.NotNull(hobbit.UpdatedAtUtc);
        Assert.Equal("alice", check.Entry(hobbit).Property("LastModifiedBy").CurrentValue);

        var log = await check.AuditLogs.OrderByDescending(l => l.Id).FirstAsync(l => l.EntityName == nameof(Book));
        Assert.Equal("Modified", log.Action);
        Assert.Equal("alice", log.UserName);
        Assert.Contains("\"Price\"", log.Changes);
    }

    [Fact]
    public async Task Concurrent_update_throws_DbUpdateConcurrencyException()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var first = db.CreateContext();
        await using var second = db.CreateContext();
        var a = await first.Books.SingleAsync(b => b.Title == "Clean Code");
        var b = await second.Books.SingleAsync(b => b.Title == "Clean Code");

        a.Stock = 1;
        await first.SaveChangesAsync();

        b.Stock = 2;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task Check_constraint_rejects_negative_stock()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var ctx = db.CreateContext();
        var book = await ctx.Books.FirstAsync(b => b.Stock == 0);
        book.Stock = -1;
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task ExecuteUpdate_changes_rows_without_loading_them()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var ctx = db.CreateContext();
        var affected = await ctx.Books.Where(b => b.Genre == Genre.Fantasy).ExecuteUpdateAsync(s => s.SetProperty(b => b.Stock, 0));
        Assert.Equal(2, affected);
        Assert.Empty(ctx.ChangeTracker.Entries());
    }

    [Fact]
    public async Task View_backed_keyless_entity_is_queryable()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        await using var ctx = db.CreateContext();
        var hobbit = await ctx.BookSummaries.SingleAsync(s => s.Title == "The Hobbit");
        Assert.Equal(2, hobbit.ReviewCount);
        Assert.Equal(4.5, hobbit.AverageRating);
    }
}
