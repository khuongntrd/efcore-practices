namespace EfPractices.DbFirst.Scaffolded;

using EfPractices.DbFirst.Scaffolded.Entities;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Practice 28: NEVER edit files in Scaffolded/ — they are overwritten by the next `scaffold --force`.
/// Put customizations in a partial class in another folder. The generated context calls OnModelCreatingPartial.
/// </summary>
public partial class LegacyShopContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // A rule the legacy database does not know about: hide discontinued products by default.
        modelBuilder.Entity<Product>().HasQueryFilter("Active", p => p.Discontinued == 0);
    }
}
