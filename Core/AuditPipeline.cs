using Infrastructure.Auditing.Abstractions;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Default implementation of IAuditPipeline that dispatches events to all registered sinks.
/// </summary>
public sealed class AuditPipeline : IAuditPipeline
{
    private readonly IEnumerable<IAuditSink> _sinks;
    private readonly IAuditPolicy _policy;
    private readonly ILogger<AuditPipeline> _logger;

    public AuditPipeline(
        IEnumerable<IAuditSink> sinks,
        IAuditPolicy policy,
        ILogger<AuditPipeline> logger)
    {
        _sinks = sinks;
        _policy = policy;
        _logger = logger;
    }

    public async Task DispatchAsync(IEnumerable<AuditEvent> events, CancellationToken cancellationToken = default)
    {
        var eventsList = events.ToList();
        if (!eventsList.Any())
            return;

        var filteredEvents = eventsList.Where(e => _policy.ShouldEmit(e)).ToList();

        if (!filteredEvents.Any())
            return;

        var tasks = _sinks.Select(sink => WriteToSinkAsync(sink, filteredEvents, cancellationToken));
        await Task.WhenAll(tasks);
    }

    private async Task WriteToSinkAsync(
        IAuditSink sink,
        IEnumerable<AuditEvent> events,
        CancellationToken cancellationToken)
    {
        try
        {
            foreach (var auditEvent in events)
            {
                await sink.WriteAsync(auditEvent, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write audit event to sink {SinkType}", sink.GetType().Name);
            // Continue with other sinks - don't fail the entire operation
        }
    }
}

