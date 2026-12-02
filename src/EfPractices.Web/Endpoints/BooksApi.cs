namespace EfPractices.Web.Endpoints;

using System.ComponentModel.DataAnnotations;
using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

// Practice 43: never expose entities directly. DTOs control the shape, avoid cycles and over-posting.
public sealed record BookDto(int Id, string Title, string Isbn, decimal Price, string Genre, int Stock, string Author, Guid Version);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public sealed class BookWriteDto
{
    [Required, StringLength(300, MinimumLength = 1)] public string Title { get; set; } = "";
    [Required, RegularExpression(@"^\d{10}(\d{3})?$", ErrorMessage = "ISBN must be 10 or 13 digits")] public string Isbn { get; set; } = "";
    [Range(0, 10_000)] public decimal Price { get; set; }
    public Genre Genre { get; set; }
    [Range(0, 100_000)] public int Stock { get; set; }
    [Range(1, int.MaxValue)] public int AuthorId { get; set; }
    /// <summary>Required for updates: the Version you read (optimistic concurrency, Practice 38).</summary>
    public Guid? Version { get; set; }
}

public static class BooksApi
{
    public static IEndpointRouteBuilder MapBooksApi(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/books").WithTags("Books");

        // GET /api/books?search=clean&page=1&pageSize=10   (anonymous, read-only => AsNoTracking + projection)
        g.MapGet("/", async (AppDbContext db, string? search, int page = 1, int pageSize = 10, CancellationToken ct = default) =>
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            page = Math.Max(page, 1);
            var query = db.Books.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                // Contains() => instr() on SQLite = CASE-SENSITIVE. LIKE is case-insensitive for ASCII on SQLite.
                // (SQL Server: depends on the column collation.)
                var pattern = $"%{search}%";
                query = query.Where(b => EF.Functions.Like(b.Title, pattern) || EF.Functions.Like(b.Author.Name, pattern));
            }

            var total = await query.CountAsync(ct);
            var items = await query.OrderBy(b => b.Title).Skip((page - 1) * pageSize).Take(pageSize)
                .Select(ToDto).ToListAsync(ct);
            return TypedResults.Ok(new PagedResult<BookDto>(items, page, pageSize, total));
        });

        g.MapGet("/{id:int}", async Task<Results<Ok<BookDto>, NotFound>> (int id, AppDbContext db, CancellationToken ct) =>
            await db.Books.AsNoTracking().Where(b => b.Id == id).Select(ToDto).SingleOrDefaultAsync(ct) is { } dto
                ? TypedResults.Ok(dto) : TypedResults.NotFound());

        // Writes need a JWT with the Admin role (Practice 49/50).
        g.MapPost("/", async (BookWriteDto input, AppDbContext db, CancellationToken ct) =>
        {
            if (Validation.Validate(input) is { } invalid) return invalid;
            if (!await db.Authors.AnyAsync(a => a.Id == input.AuthorId, ct)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["AuthorId"] = ["Unknown author"] });
            if (await db.Books.IgnoreQueryFilters().AnyAsync(b => b.Isbn == input.Isbn, ct)) return Results.Conflict(new { error = "ISBN already exists" });

            var book = new Book { Title = input.Title, Isbn = input.Isbn, Price = input.Price, Genre = input.Genre, Stock = input.Stock, AuthorId = input.AuthorId };
            db.Books.Add(book);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/books/{book.Id}", await db.Books.Where(b => b.Id == book.Id).Select(ToDto).SingleAsync(ct));
        }).RequireAuthorization("ApiAdmin");

        g.MapPut("/{id:int}", async (int id, BookWriteDto input, AppDbContext db, CancellationToken ct) =>
        {
            if (Validation.Validate(input) is { } invalid) return invalid;
            if (input.Version is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["Version"] = ["Version is required for updates"] });

            var book = await db.Books.FindAsync([id], ct);
            if (book is null) return Results.NotFound();

            // Tell EF which version the CLIENT saw; the UPDATE will include "WHERE Version = @thatVersion".
            db.Entry(book).Property(b => b.Version).OriginalValue = input.Version.Value;
            book.Title = input.Title; book.Isbn = input.Isbn; book.Price = input.Price;
            book.Genre = input.Genre; book.Stock = input.Stock; book.AuthorId = input.AuthorId;
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict(new { error = "The book was modified by someone else. Reload and retry." });
            }
            return Results.Ok(await db.Books.Where(b => b.Id == id).Select(ToDto).SingleAsync(ct));
        }).RequireAuthorization("ApiAdmin");

        g.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var book = await db.Books.FindAsync([id], ct);
            if (book is null) return Results.NotFound();
            db.Books.Remove(book);                 // soft delete via interceptor
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization("ApiAdmin");

        return app;
    }

    // An Expression (not a Func) so EF translates it to SQL: only these columns are selected.
    private static readonly System.Linq.Expressions.Expression<Func<Book, BookDto>> ToDto = b =>
        new BookDto(b.Id, b.Title, b.Isbn, b.Price, b.Genre.ToString(), b.Stock, b.Author.Name, b.Version);
}
