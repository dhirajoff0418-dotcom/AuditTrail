namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Dispatches audit events to registered sinks.
/// </summary>
public interface IAuditPipeline
{
    /// <summary>
    /// Dispatches audit events to all registered sinks.
    /// </summary>
    Task DispatchAsync(IEnumerable<AuditEvent> events, CancellationToken cancellationToken = default);
}

