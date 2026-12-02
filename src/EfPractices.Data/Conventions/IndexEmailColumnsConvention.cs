namespace EfPractices.Data.Conventions;

using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

/// <summary>
/// Practice 13: a custom convention runs while the model is being finalized, for every entity.
/// Rule: any string property named "Email" (or ending with "Email") gets a non-unique index.
/// </summary>
public sealed class IndexEmailColumnsConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (entityType.IsOwned()) continue;
            foreach (var property in entityType.GetDeclaredProperties())
            {
                if (property.ClrType == typeof(string) && property.Name.EndsWith("Email", StringComparison.Ordinal))
                {
                    entityType.Builder.HasIndex([property]);
                }
            }
        }
    }
}
