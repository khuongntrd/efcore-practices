namespace EfPractices.Domain.Entities;

public class Review
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public required string Reviewer { get; set; }
    public int Rating { get; set; }                     // 1..5, enforced by a check constraint
    public string? Comment { get; set; }
}
