namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Represents a sink that persists audit events to a storage backend.
/// </summary>
public interface IAuditSink
{
    /// <summary>
    /// Writes an audit event to the sink.
    /// </summary>
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default);
}

