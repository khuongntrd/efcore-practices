namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> b)
    {
        b.ToTable("Books", t => t.HasCheckConstraint("CK_Books_Stock_NonNegative", "\"Stock\" >= 0"));

        b.Property(x => x.Title).HasMaxLength(300);
        b.Property(x => x.Isbn).HasMaxLength(20);
        b.HasIndex(x => x.Isbn).IsUnique();
        b.HasIndex(x => new { x.Genre, x.PublishedOn });     // composite index

        // Practice 38: optimistic concurrency. EF adds "WHERE Version = @original" to UPDATE/DELETE.
        // (SQL Server could use .IsRowVersion() on a byte[]; SQLite has no rowversion so we use a Guid.)
        b.Property(x => x.Version).IsConcurrencyToken();

        // Practice 14: shadow property. Exists in the model + table, but not on the CLR class.
        b.Property<string>("LastModifiedBy").HasMaxLength(256);

        // Practice 10: one-to-one, BookDetail.BookId is both PK and FK
        b.HasOne(x => x.Detail)
         .WithOne(d => d.Book)
         .HasForeignKey<BookDetail>(d => d.BookId)
         .OnDelete(DeleteBehavior.Cascade);

        // Practice 10: many-to-many with an implicit join table "BookTags"
        b.HasMany(x => x.Tags)
         .WithMany(t => t.Books)
         .UsingEntity(j => j.ToTable("BookTags"));

        b.HasMany(x => x.Reviews)
         .WithOne(r => r.Book)
         .HasForeignKey(r => r.BookId);
    }
}
