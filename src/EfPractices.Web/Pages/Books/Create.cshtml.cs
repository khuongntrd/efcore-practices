namespace EfPractices.Web.Pages.Books;

using EfPractices.Data;
using EfPractices.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class CreateModel(AppDbContext db) : BookFormModel(db)
{
    public async Task OnGetAsync() => await LoadListsAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        if (await Db.Books.IgnoreQueryFilters().AnyAsync(b => b.Isbn == Input.Isbn))
            ModelState.AddModelError("Input.Isbn", "This ISBN already exists (maybe in the recycle bin).");
        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return Page();
        }

        var book = new Book { Title = Input.Title, Isbn = Input.Isbn };
        await ApplyInputAsync(book);
        Db.Books.Add(book);
        await Db.SaveChangesAsync();
        TempData["Message"] = $"Created '{book.Title}' (id {book.Id}).";
        return RedirectToPage("Index");
    }
}
