namespace EfPractices.Web.Pages.Books;

using EfPractices.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Practice 38 in a web UI: the Version travels in a hidden field. If another user saved in between,
/// SaveChanges throws DbUpdateConcurrencyException and we show both values instead of silently overwriting.
/// Try it: open Edit in two tabs, save in tab 1, then save in tab 2.
/// </summary>
[Authorize]
public class EditModel(AppDbContext db) : BookFormModel(db)
{
    public async Task<IActionResult> OnGetAsync(int id)
    {
        var book = await Db.Books.AsNoTracking().Include(b => b.Tags).SingleOrDefaultAsync(b => b.Id == id);
        if (book is null) return NotFound();
        Input = new BookInput
        {
            Id = book.Id, Title = book.Title, Isbn = book.Isbn, Price = book.Price, PublishedOn = book.PublishedOn,
            Genre = book.Genre, Stock = book.Stock, AuthorId = book.AuthorId, Version = book.Version,
            TagIds = book.Tags.Select(t => t.Id).ToList(),
        };
        await LoadListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) { await LoadListsAsync(); return Page(); }

        var book = await Db.Books.Include(b => b.Tags).SingleOrDefaultAsync(b => b.Id == Input.Id);
        if (book is null) return NotFound();

        Db.Entry(book).Property(b => b.Version).OriginalValue = Input.Version;   // the version the USER saw
        await ApplyInputAsync(book);

        try
        {
            await Db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var current = await ex.Entries.Single().GetDatabaseValuesAsync();
            if (current is null)
            {
                ModelState.AddModelError("", "This book was deleted by another user.");
            }
            else
            {
                ModelState.AddModelError("", $"Someone else changed this book while you were editing " +
                    $"(now: title '{current["Title"]}', price {current["Price"]}, stock {current["Stock"]}). " +
                    "Click Save again to overwrite with your values.");
                Input.Version = (Guid)current["Version"]!;      // next submit will win
                ModelState.Remove("Input.Version");
            }
            await LoadListsAsync();
            return Page();
        }

        TempData["Message"] = $"Saved '{book.Title}'.";
        return RedirectToPage("Index");
    }
}
