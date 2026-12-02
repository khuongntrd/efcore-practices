namespace EfPractices.Data;

using System.Linq.Expressions;
using EfPractices.Data.Conventions;
using EfPractices.Domain.Common;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// The code-first model used by most practices.
/// Note: no OnConfiguring here. Provider, connection string and MigrationsAssembly are chosen
/// by whoever creates the context (DI in the web app, a design-time factory for the CLI, tests...).
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookDetail> BookDetails => Set<BookDetail>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<BookSummary> BookSummaries => Set<BookSummary>();

    /// <summary>Practice 13: pre-convention configuration applies to every property of a CLR type.</summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(500);       // overridable per property
        configurationBuilder.Properties<Genre>().HaveConversion<string>().HaveMaxLength(32);
        configurationBuilder.Properties<OrderStatus>().HaveConversion<string>().HaveMaxLength(32);
        configurationBuilder.Properties<OrderId>().HaveConversion<OrderIdConverter>();

        // Practice 13: a custom model-building convention (adds an index to every "Email" column).
        configurationBuilder.Conventions.Add(_ => new IndexEmailColumnsConvention());
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Practice 08: pick up every IEntityTypeConfiguration<T> in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Practice 34: one soft-delete filter for every ISoftDelete entity.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ISoftDelete).IsAssignableFrom(entityType.ClrType) && entityType.BaseType is null)
            {
                var p = Expression.Parameter(entityType.ClrType, "e");
                var body = Expression.Equal(
                    Expression.Property(p, nameof(ISoftDelete.IsDeleted)),
                    Expression.Constant(false));
                // EF 10 named filters: can be disabled individually with IgnoreQueryFilters(["SoftDelete"])
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(QueryFilters.SoftDelete, Expression.Lambda(body, p));
            }
        }
    }
}

public static class QueryFilters
{
    public const string SoftDelete = "SoftDelete";
}
