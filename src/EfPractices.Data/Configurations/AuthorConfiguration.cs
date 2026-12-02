namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

/// <summary>Practice 07/08: Fluent API kept next to the entity it configures.</summary>
public class AuthorConfiguration : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> b)
    {
        b.Property(a => a.Name).HasMaxLength(200);
        b.Property(a => a.Email).HasMaxLength(320);
        b.Property(a => a.Bio).HasMaxLength(4000);          // overrides the 500 pre-convention

        // Practice 11: complex type => columns live in the Authors table (Address_City, ...)
        b.ComplexProperty(a => a.Address, address =>
        {
            address.Property(x => x.Street).HasMaxLength(200);
            address.Property(x => x.City).HasMaxLength(100);
            address.Property(x => x.Country).HasMaxLength(100);
        });

        // Practice 09: one-to-many, configured from the "one" side
        b.HasMany(a => a.Books)
         .WithOne(bk => bk.Author)
         .HasForeignKey(bk => bk.AuthorId)
         .OnDelete(DeleteBehavior.Restrict);               // cannot delete an author that still has books
    }
}
