namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class BookDetailConfiguration : IEntityTypeConfiguration<BookDetail>
{
    public void Configure(EntityTypeBuilder<BookDetail> b)
    {
        b.HasKey(d => d.BookId);                       // not "Id", so convention cannot find it
        b.Property(d => d.Language).HasMaxLength(10);
        b.Property(d => d.Summary).HasMaxLength(4000);
        // Same filter as Book: a required dependent of a filtered principal should be filtered too.
        b.HasQueryFilter(QueryFilters.SoftDelete, d => !d.Book.IsDeleted);
    }
}
