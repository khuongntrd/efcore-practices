namespace EfPractices.Web.Pages.Books;

using System.ComponentModel.DataAnnotations;
using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

public class DetailsModel(AppDbContext db) : PageModel
{
    public Book? Book { get; private set; }

    [BindProperty, Required, StringLength(100)] public string Reviewer { get; set; } = "";
    [BindProperty, Range(1, 5)] public int Rating { get; set; } = 5;
    [BindProperty, StringLength(2000)] public string? Comment { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        // Eager loading (Practice 30). AsSplitQuery: 2 collections => avoid a cartesian product.
        Book = await db.Books.AsNoTracking()
            .Include(b => b.Author).Include(b => b.Detail).Include(b => b.Tags).Include(b => b.Reviews)
            .AsSplitQuery()
            .SingleOrDefaultAsync(b => b.Id == id);
        if (Book is null) return NotFound();
        Reviewer = User.Identity?.Name ?? "";
        return Page();
    }

    public async Task<IActionResult> OnPostReviewAsync(int id)
    {
        if (!ModelState.IsValid) return await OnGetAsync(id);
        if (!await db.Books.AnyAsync(b => b.Id == id)) return NotFound();
        db.Reviews.Add(new Review { BookId = id, Reviewer = Reviewer, Rating = Rating, Comment = Comment });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }
}
