namespace EfPractices.Web.Pages.Books;

using EfPractices.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

/// <summary>Shared by Create and Edit: dropdown data + copying the form into the entity.</summary>
public abstract class BookFormModel(AppDbContext db) : PageModel
{
    protected AppDbContext Db { get; } = db;

    [BindProperty] public BookInput Input { get; set; } = new();
    public SelectList Authors { get; private set; } = default!;
    public MultiSelectList Tags { get; private set; } = default!;

    protected async Task LoadListsAsync()
    {
        Authors = new SelectList(await Db.Authors.AsNoTracking().OrderBy(a => a.Name).ToListAsync(), "Id", "Name");
        Tags = new MultiSelectList(await Db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync(), "Id", "Name", Input.TagIds);
    }

    protected async Task ApplyInputAsync(Domain.Entities.Book book)
    {
        book.Title = Input.Title;
        book.Isbn = Input.Isbn;
        book.Price = Input.Price;
        book.PublishedOn = Input.PublishedOn;
        book.Genre = Input.Genre;
        book.Stock = Input.Stock;
        book.AuthorId = Input.AuthorId;
        // many-to-many: replace the tag set (EF computes INSERT/DELETE on BookTags)
        book.Tags.Clear();
        book.Tags.AddRange(await Db.Tags.Where(t => Input.TagIds.Contains(t.Id)).ToListAsync());
    }
}
