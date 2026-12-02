namespace EfPractices.Web.Pages.Books;

using System.ComponentModel.DataAnnotations;
using EfPractices.Domain.Entities;

/// <summary>Form model (a.k.a. view model). Binding straight to the entity invites over-posting.</summary>
public class BookInput
{
    public int Id { get; set; }
    [Required, StringLength(300)] public string Title { get; set; } = "";
    [Required, RegularExpression(@"^\d{10}(\d{3})?$", ErrorMessage = "ISBN must be 10 or 13 digits")] public string Isbn { get; set; } = "";
    [Range(0, 10_000)] public decimal Price { get; set; }
    [DataType(DataType.Date)] public DateOnly? PublishedOn { get; set; }
    public Genre Genre { get; set; }
    [Range(0, 100_000)] public int Stock { get; set; }
    [Display(Name = "Author")] public int AuthorId { get; set; }
    public List<int> TagIds { get; set; } = [];
    /// <summary>Hidden field: the concurrency token the user saw when the form was rendered.</summary>
    public Guid Version { get; set; }
}
