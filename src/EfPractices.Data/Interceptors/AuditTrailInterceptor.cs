namespace EfPractices.Data.Interceptors;

using System.Text.Json;
using EfPractices.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// Practice 40: write an AuditLog row for each changed entity, in the same transaction as the change.
/// Limitation (by design, keep it simple): keys of newly added rows are not known yet, so they show as "(new)".
/// A production version would capture entries in SavingChanges and write the log in SavedChanges.
/// </summary>
public sealed class AuditTrailInterceptor(ICurrentUser currentUser, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditLogs(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        AddAuditLogs(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void AddAuditLogs(DbContext? context)
    {
        if (context is null) return;
        context.ChangeTracker.DetectChanges();

        var logs = context.ChangeTracker.Entries()
            .Where(e => e.Entity is not AuditLog && e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Where(e => e.Metadata.ClrType.Namespace?.StartsWith("EfPractices.Domain") == true)
            .Select(ToAuditLog)
            .ToList();

        context.Set<AuditLog>().AddRange(logs);
    }

    private AuditLog ToAuditLog(EntityEntry entry)
    {
        var keys = entry.Properties
            .Where(p => p.Metadata.IsPrimaryKey())
            .ToDictionary(p => p.Metadata.Name, p => p.IsTemporary ? "(new)" : p.CurrentValue?.ToString());

        Dictionary<string, object?>? changes = null;
        if (entry.State == EntityState.Modified)
        {
            changes = entry.Properties
                .Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
                .ToDictionary(p => p.Metadata.Name, p => (object?)new { old = p.OriginalValue, @new = p.CurrentValue });
        }

        return new AuditLog
        {
            EntityName = entry.Metadata.ClrType.Name,
            Action = entry.State.ToString(),
            KeyValues = JsonSerializer.Serialize(keys),
            Changes = changes is null ? null : JsonSerializer.Serialize(changes),
            UserName = currentUser.UserName,
            TimestampUtc = clock.GetUtcNow().UtcDateTime,
        };
    }
}
