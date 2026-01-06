using Infrastructure.Auditing.Abstractions;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Factory for creating audit events from entity changes.
/// </summary>
public sealed class AuditEventFactory
{
    private readonly IAuditContextProvider _contextProvider;
    private readonly IAuditConfigurator _configurator;
    private readonly ChangeDiffer _differ;
    private readonly AuditOptions _options;

    public AuditEventFactory(
        IAuditContextProvider contextProvider,
        IAuditConfigurator configurator,
        ChangeDiffer differ,
        AuditOptions options)
    {
        _contextProvider = contextProvider;
        _configurator = configurator;
        _differ = differ;
        _options = options;
    }

    public AuditEvent CreateEvent(
        Type entityType,
        object? before,
        object? after,
        AuditOperation operation,
        IEnumerable<string>? modifiedProperties = null,
        Dictionary<string, object?>? metadata = null)
    {
        var context = _contextProvider.Get();
        var entityName = _options.EntityNameResolver(entityType);
        var entityId = after != null 
            ? _options.EntityIdResolver(after) 
            : (before != null ? _options.EntityIdResolver(before) : "unknown");

        var changes = _differ.ComputeChanges(entityType, before, after, modifiedProperties);

        return new AuditEvent(
            EntityType: entityName,
            EntityId: entityId,
            Operation: operation,
            Context: context,
            Changes: changes,
            Metadata: metadata ?? new Dictionary<string, object?>()
        );
    }
}

