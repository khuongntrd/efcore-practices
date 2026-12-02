namespace EfPractices.Web.Pages;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

public class IndexModel(AppDbContext db) : PageModel
{
    public int Books { get; private set; }
    public int Authors { get; private set; }
    public int Reviews { get; private set; }
    public IReadOnlyList<string> AppliedMigrations { get; private set; } = [];
    public IReadOnlyList<BookSummary> TopRated { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Books = await db.Books.CountAsync();
        Authors = await db.Authors.CountAsync();
        Reviews = await db.Reviews.CountAsync();
        AppliedMigrations = [.. await db.Database.GetAppliedMigrationsAsync()];
        TopRated = await db.BookSummaries.Where(s => s.AverageRating != null).OrderByDescending(s => s.AverageRating).Take(3).ToListAsync();
    }
}
