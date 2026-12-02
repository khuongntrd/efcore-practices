namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable(t => t.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" BETWEEN 1 AND 5"));
        b.Property(r => r.Reviewer).HasMaxLength(100);
        b.Property(r => r.Comment).HasMaxLength(2000);
        b.HasQueryFilter(QueryFilters.SoftDelete, r => !r.Book.IsDeleted);
    }
}
