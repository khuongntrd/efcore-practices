namespace EfPractices.Data;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Practice 20: sample data for development.
/// HasData (see TagConfiguration) = static reference data that lives inside migrations.
/// UseSeeding/UseAsyncSeeding (this class) = run on Migrate()/EnsureCreated(), can use any logic, must be idempotent.
/// </summary>
public static class BookstoreSeeder
{
    public static void Seed(DbContext db, bool _) => SeedAsync(db, _, CancellationToken.None).GetAwaiter().GetResult();

    public static async Task SeedAsync(DbContext db, bool _, CancellationToken ct)
    {
        var authors = db.Set<Author>();
        if (await authors.AnyAsync(ct)) return;      // idempotent: only seed an empty database

        var tags = await db.Set<Tag>().ToDictionaryAsync(t => t.Name, ct);

        var tolkien = new Author
        {
            Name = "J.R.R. Tolkien",
            Email = "tolkien@example.com",
            Address = new Address { Street = "20 Northmoor Road", City = "Oxford", Country = "UK" },
        };
        var martin = new Author { Name = "Robert C. Martin", Email = "unclebob@example.com" };
        var harari = new Author { Name = "Yuval Noah Harari" };

        authors.AddRange(tolkien, martin, harari);

        db.Set<Book>().AddRange(
            new Book
            {
                Title = "The Hobbit", Isbn = "9780547928227", Price = 10.99m, Genre = Genre.Fantasy, Stock = 12,
                PublishedOn = new DateOnly(1937, 9, 21), Author = tolkien,
                Detail = new BookDetail { Pages = 310, Summary = "Bilbo goes there and back again." },
                Tags = [tags["classic"], tags["bestseller"]],
                Reviews =
                [
                    new Review { Reviewer = "ana", Rating = 5, Comment = "Timeless." },
                    new Review { Reviewer = "binh", Rating = 4 },
                ],
            },
            new Book
            {
                Title = "The Fellowship of the Ring", Isbn = "9780547928210", Price = 12.50m, Genre = Genre.Fantasy, Stock = 5,
                PublishedOn = new DateOnly(1954, 7, 29), Author = tolkien, Tags = [tags["classic"]],
            },
            new Book
            {
                Title = "Clean Code", Isbn = "9780132350884", Price = 37.99m, Genre = Genre.Programming, Stock = 20,
                PublishedOn = new DateOnly(2008, 8, 1), Author = martin, Tags = [tags["beginner"], tags["bestseller"]],
                Detail = new BookDetail { Pages = 464, Summary = "A handbook of agile software craftsmanship." },
                Reviews = [new Review { Reviewer = "chi", Rating = 5, Comment = "Changed how I name things." }],
            },
            new Book
            {
                Title = "Clean Architecture", Isbn = "9780134494166", Price = 29.99m, Genre = Genre.Programming, Stock = 0,
                PublishedOn = new DateOnly(2017, 9, 10), Author = martin, Tags = [tags["advanced"]],
            },
            new Book
            {
                Title = "Sapiens", Isbn = "9780062316097", Price = 18.00m, Genre = Genre.History, Stock = 7,
                PublishedOn = new DateOnly(2011, 1, 1), Author = harari, Tags = [tags["bestseller"]],
                Reviews = [new Review { Reviewer = "dung", Rating = 3, Comment = "Big ideas, bold claims." }],
            });

        db.Set<Promotion>().AddRange(
            new PercentagePromotion { Code = "WELCOME10", Percent = 10, StartsAtUtc = DateTime.UtcNow.AddDays(-1), EndsAtUtc = DateTime.UtcNow.AddYears(1) },
            new FixedAmountPromotion { Code = "MINUS5", Amount = 5, StartsAtUtc = DateTime.UtcNow.AddDays(-1), EndsAtUtc = DateTime.UtcNow.AddMonths(1) });

        await db.SaveChangesAsync(ct);
    }
}
