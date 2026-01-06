using Infrastructure.Auditing.Abstractions;
using System.Collections.Concurrent;

namespace Infrastructure.Auditing.Sinks;

/// <summary>
/// In-memory audit sink for testing and development.
/// </summary>
public sealed class InMemoryAuditSink : IAuditSink
{
    private static readonly ConcurrentBag<AuditEvent> _events = new();

    public static IReadOnlyCollection<AuditEvent> Events => _events.ToList().AsReadOnly();

    public static void Clear() => _events.Clear();

    public Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        _events.Add(auditEvent);
        return Task.CompletedTask;
    }
}

