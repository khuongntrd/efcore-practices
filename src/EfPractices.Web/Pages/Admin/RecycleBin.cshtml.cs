namespace EfPractices.Web.Pages.Admin;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

/// <summary>Practice 34: bypass the named "SoftDelete" filter to list and restore deleted rows. Admin only.</summary>
public class RecycleBinModel(AppDbContext db) : PageModel
{
    public IReadOnlyList<Book> Deleted { get; private set; } = [];

    public async Task OnGetAsync() =>
        Deleted = await db.Books.IgnoreQueryFilters([QueryFilters.SoftDelete]).AsNoTracking()
            .Where(b => b.IsDeleted).OrderByDescending(b => b.DeletedAtUtc).ToListAsync();

    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        var book = await db.Books.IgnoreQueryFilters([QueryFilters.SoftDelete]).SingleOrDefaultAsync(b => b.Id == id);
        if (book is null) return NotFound();
        book.IsDeleted = false;
        book.DeletedAtUtc = null;
        await db.SaveChangesAsync();
        TempData["Message"] = $"Restored '{book.Title}'.";
        return RedirectToPage();
    }

    /// <summary>A real DELETE, bypassing the interceptor on purpose with ExecuteDelete (Practice 33).</summary>
    public async Task<IActionResult> OnPostPurgeAsync(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Reviews.IgnoreQueryFilters().Where(r => r.BookId == id).ExecuteDeleteAsync();
        var n = await db.Books.IgnoreQueryFilters().Where(b => b.Id == id && b.IsDeleted).ExecuteDeleteAsync();
        await tx.CommitAsync();
        TempData["Message"] = n == 1 ? "Permanently deleted." : "Nothing deleted (is it referenced by an order?).";
        return RedirectToPage();
    }
}
