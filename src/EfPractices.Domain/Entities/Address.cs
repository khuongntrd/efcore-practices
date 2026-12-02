namespace EfPractices.Domain.Entities;

/// <summary>Practice 11: a value object without its own identity. Mapped as a complex type.</summary>
public record Address
{
    public required string Street { get; init; }
    public required string City { get; init; }
    public required string Country { get; init; }
}
