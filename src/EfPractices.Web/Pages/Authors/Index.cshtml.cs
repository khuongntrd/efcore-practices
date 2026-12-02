namespace EfPractices.Web.Pages.Authors;

using EfPractices.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

public record AuthorRow(int Id, string Name, string? Email, string? City, int BookCount, decimal? AvgPrice, string? LatestTitle);

/// <summary>Practice 04/11: one SQL query with sub-aggregates and a complex type column.</summary>
public class IndexModel(AppDbContext db) : PageModel
{
    public IReadOnlyList<AuthorRow> Rows { get; private set; } = [];
    public string Sql { get; private set; } = "";

    public async Task OnGetAsync()
    {
        var query = db.Authors.AsNoTracking()
            .OrderBy(a => a.Name)
            .Select(a => new AuthorRow(
                a.Id, a.Name, a.Email,
                a.Address == null ? null : a.Address.City,
                a.Books.Count,
                a.Books.Average(b => (decimal?)b.Price),
                a.Books.OrderByDescending(b => b.PublishedOn).Select(b => b.Title).FirstOrDefault()));
        Sql = query.ToQueryString();
        Rows = await query.ToListAsync();
    }
}
