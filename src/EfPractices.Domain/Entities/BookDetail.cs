namespace EfPractices.Domain.Entities;

/// <summary>Practice 10: one-to-one. Shares the primary key with Book (BookId is PK and FK).</summary>
public class BookDetail
{
    public int BookId { get; set; }
    public int Pages { get; set; }
    public string Language { get; set; } = "en";
    public string? Summary { get; set; }
    public Book Book { get; set; } = null!;
}
