namespace EfPractices.Web.Pages.Books;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

public record BookRow(int Id, string Title, string Author, Genre Genre, decimal Price, int Stock, string Tags, double? Rating);

/// <summary>Practice 42/43: read-only list = AsNoTracking + projection + server-side paging.</summary>
public class IndexModel(AppDbContext db) : PageModel
{
    public const int PageSize = 5;

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public Genre? Genre { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int PageNumber { get; set; } = 1;

    public IReadOnlyList<BookRow> Rows { get; private set; } = [];
    public int Total { get; private set; }
    public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);

    public async Task OnGetAsync()
    {
        IQueryable<Book> q = db.Books.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var pattern = $"%{Search}%";   // LIKE: case-insensitive on SQLite, unlike Contains()
            q = q.Where(b => EF.Functions.Like(b.Title, pattern) || EF.Functions.Like(b.Author.Name, pattern) || b.Isbn == Search);
        }
        if (Genre is not null)
            q = q.Where(b => b.Genre == Genre);

        Total = await q.CountAsync();
        PageNumber = Math.Clamp(PageNumber, 1, Math.Max(1, TotalPages));

        Rows = await q.OrderBy(b => b.Title)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize)
            .Select(b => new BookRow(
                b.Id, b.Title, b.Author.Name, b.Genre, b.Price, b.Stock,
                string.Join(", ", b.Tags.Select(t => t.Name)),
                b.Reviews.Average(r => (double?)r.Rating)))
            .ToListAsync();
    }
}
