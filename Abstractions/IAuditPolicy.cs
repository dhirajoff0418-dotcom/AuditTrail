namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Determines whether an audit event should be emitted.
/// </summary>
public interface IAuditPolicy
{
    /// <summary>
    /// Determines if an audit event should be emitted.
    /// </summary>
    bool ShouldEmit(AuditEvent auditEvent);
}

