namespace EfPractices.Domain.Entities;

/// <summary>
/// Practice 19: a keyless entity mapped to a SQL VIEW. EF never creates views by itself,
/// the view is created in a hand-written (custom) migration: AddBookSummaryView.
/// </summary>
public class BookSummary
{
    public int BookId { get; set; }
    public required string Title { get; set; }
    public required string AuthorName { get; set; }
    public int ReviewCount { get; set; }
    public double? AverageRating { get; set; }
}
