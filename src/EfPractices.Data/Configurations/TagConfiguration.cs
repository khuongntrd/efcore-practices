namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> b)
    {
        b.Property(t => t.Name).HasMaxLength(50);
        b.HasIndex(t => t.Name).IsUnique();

        // Practice 20: HasData seed data becomes part of migrations (INSERT in Up, DELETE in Down).
        b.HasData(
            new Tag { Id = 1, Name = "classic" },
            new Tag { Id = 2, Name = "bestseller" },
            new Tag { Id = 3, Name = "beginner" },
            new Tag { Id = 4, Name = "advanced" });
    }
}
