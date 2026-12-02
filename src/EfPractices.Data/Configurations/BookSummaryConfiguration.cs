namespace EfPractices.Data.Configurations;

using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class BookSummaryConfiguration : IEntityTypeConfiguration<BookSummary>
{
    public void Configure(EntityTypeBuilder<BookSummary> b)
    {
        b.HasNoKey();                       // read-only, not tracked
        b.ToView("vw_BookSummaries");       // migrations ignore views: we create it with custom SQL
    }
}
