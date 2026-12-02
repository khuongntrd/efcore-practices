namespace EfPractices.Web.Pages.Books;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class DeleteModel(AppDbContext db) : PageModel
{
    public Book? Book { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Book = await db.Books.AsNoTracking().Include(b => b.Author).SingleOrDefaultAsync(b => b.Id == id);
        return Book is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var book = await db.Books.FindAsync(id);
        if (book is null) return NotFound();
        db.Books.Remove(book);           // the interceptor converts this to a soft delete (Practice 34/39)
        await db.SaveChangesAsync();
        TempData["Message"] = $"'{book.Title}' moved to the recycle bin.";
        return RedirectToPage("Index");
    }
}
