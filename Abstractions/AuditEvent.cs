namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Represents the type of operation performed on an entity.
/// </summary>
public enum AuditOperation
{
    Create,
    Update,
    Patch,
    Delete
}

/// <summary>
/// Represents a complete audit event capturing entity changes.
/// </summary>
public sealed record AuditEvent(
    string EntityType,
    string EntityId,
    AuditOperation Operation,
    AuditContext Context,
    IReadOnlyCollection<AuditChange> Changes,
    IReadOnlyDictionary<string, object?> Metadata);

