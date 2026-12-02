namespace EfPractices.Domain.Entities;

/// <summary>Practice 40: written by AuditTrailInterceptor from the ChangeTracker.</summary>
public class AuditLog
{
    public long Id { get; set; }
    public required string EntityName { get; set; }
    public required string Action { get; set; }        // Added / Modified / Deleted
    public required string KeyValues { get; set; }     // JSON
    public string? Changes { get; set; }               // JSON: { "Price": { "old": 10, "new": 12 } }
    public string? UserName { get; set; }
    public DateTime TimestampUtc { get; set; }
}
