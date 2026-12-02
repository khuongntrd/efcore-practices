namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.Property(a => a.EntityName).HasMaxLength(100);
        b.Property(a => a.Action).HasMaxLength(16);
        b.Property(a => a.KeyValues).HasMaxLength(200);
        b.Property(a => a.Changes).HasMaxLength(8000);
        b.Property(a => a.UserName).HasMaxLength(256);
        b.HasIndex(a => a.TimestampUtc);
    }
}
