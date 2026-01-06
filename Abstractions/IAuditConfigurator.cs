namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Configures audit behavior for entities and fields.
/// </summary>
public interface IAuditConfigurator
{
    /// <summary>
    /// Determines if an entity type should be audited.
    /// </summary>
    bool IsEntityIncluded(Type entityType);

    /// <summary>
    /// Determines if a field should be included in audit events.
    /// </summary>
    bool IsFieldIncluded(Type entityType, string fieldName);

    /// <summary>
    /// Determines if a field contains sensitive data.
    /// </summary>
    bool IsSensitive(Type entityType, string fieldName);

    /// <summary>
    /// Resolves the audit operation from the entry state.
    /// </summary>
    AuditOperation ResolveOperation(object entryState, bool isPartialUpdate);
}

