namespace EfPractices.Data.Interceptors;

using EfPractices.Domain.Common;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// Practice 39: cross-cutting rules applied to every SaveChanges, without touching business code:
///   - CreatedAtUtc / UpdatedAtUtc timestamps (IAuditable)
///   - soft delete: turn DELETE into UPDATE IsDeleted = 1 (ISoftDelete)
///   - new concurrency token on every Book update (Practice 38)
///   - fill the "LastModifiedBy" shadow property (Practice 14)
/// </summary>
public sealed class AuditableEntityInterceptor(ICurrentUser currentUser, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Apply(DbContext? context)
    {
        if (context is null) return;
        context.ChangeTracker.DetectChanges();
        var now = clock.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is ISoftDelete softDelete && entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                softDelete.IsDeleted = true;
                softDelete.DeletedAtUtc = now;
            }

            if (entry.Entity is IAuditable auditable)
            {
                if (entry.State == EntityState.Added) auditable.CreatedAtUtc = now;
                else if (entry.State == EntityState.Modified) auditable.UpdatedAtUtc = now;
            }

            if (entry.Entity is Book book && entry.State is EntityState.Added or EntityState.Modified)
            {
                if (entry.State == EntityState.Modified) book.Version = Guid.NewGuid();
                entry.Property("LastModifiedBy").CurrentValue = currentUser.UserName;
            }
        }
    }
}
