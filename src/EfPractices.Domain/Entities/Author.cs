namespace EfPractices.Domain.Entities;

using EfPractices.Domain.Common;

public class Author : IAuditable
{
    public int Id { get; set; }                         // convention: "Id" => primary key
    public required string Name { get; set; }           // non-nullable reference type => NOT NULL
    public string? Email { get; set; }                  // nullable => NULL allowed
    public string? Bio { get; set; }
    public Address? Address { get; set; }               // Practice 11: complex type / owned type

    public List<Book> Books { get; set; } = [];         // Practice 09: one-to-many (collection navigation)

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}
