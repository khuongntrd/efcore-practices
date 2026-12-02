namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

/// <summary>
/// Practice 15: TPH (table-per-hierarchy) is the default: one "Promotions" table + a discriminator.
/// Try: b.UseTptMappingStrategy() or b.UseTpcMappingStrategy() and compare the generated migration.
/// </summary>
public class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> b)
    {
        b.Property(p => p.Code).HasMaxLength(40);
        b.HasIndex(p => p.Code).IsUnique();
        b.HasDiscriminator<string>("Kind")
         .HasValue<PercentagePromotion>("percent")
         .HasValue<FixedAmountPromotion>("fixed");
        b.Property("Kind").HasMaxLength(16);
    }
}
