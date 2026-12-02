namespace EfPractices.Domain.Common;

/// <summary>Practice 39: timestamps filled automatically by AuditableEntityInterceptor.</summary>
public interface IAuditable
{
    DateTime CreatedAtUtc { get; set; }
    DateTime? UpdatedAtUtc { get; set; }
}

/// <summary>Practice 34/39: rows are never physically deleted, a global query filter hides them.</summary>
public interface ISoftDelete
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAtUtc { get; set; }
}
