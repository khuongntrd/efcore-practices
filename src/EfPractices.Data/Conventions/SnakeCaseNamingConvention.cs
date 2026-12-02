namespace EfPractices.Data.Conventions;

using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

/// <summary>
/// Practice 13 (exercise): rename tables and columns to snake_case (BookDetails -> book_details).
/// Not enabled in AppDbContext (it would change every migration); the console lab uses it on a tiny model.
/// Enable it with: configurationBuilder.Conventions.Add(_ => new SnakeCaseNamingConvention());
/// </summary>
public sealed class SnakeCaseNamingConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (entityType.GetTableName() is { } table && !entityType.IsOwned())
                entityType.Builder.ToTable(ToSnakeCase(table));

            foreach (var property in entityType.GetProperties())
                property.Builder.HasColumnName(ToSnakeCase(property.GetColumnName()));
        }
    }

    public static string ToSnakeCase(string name)
    {
        var sb = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c) && i > 0 && name[i - 1] != '_' && !char.IsUpper(name[i - 1])) sb.Append('_');
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
