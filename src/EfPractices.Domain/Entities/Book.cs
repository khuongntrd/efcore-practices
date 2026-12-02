namespace EfPractices.Domain.Entities;

using EfPractices.Domain.Common;

public class Book : IAuditable, ISoftDelete
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Isbn { get; set; }           // unique index (Practice 08)
    public decimal Price { get; set; }                  // precision set by pre-convention (Practice 13)
    public DateOnly? PublishedOn { get; set; }
    public Genre Genre { get; set; }                    // enum -> string (Practice 12)
    public int Stock { get; set; }

    public int AuthorId { get; set; }                   // convention: <Navigation>Id => foreign key
    public Author Author { get; set; } = null!;

    public BookDetail? Detail { get; set; }             // Practice 10: one-to-one
    public List<Tag> Tags { get; set; } = [];           // Practice 10: many-to-many (skip navigation)
    public List<Review> Reviews { get; set; } = [];

    /// <summary>Practice 38: optimistic concurrency token. Regenerated on every update.</summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
}
