using System.Reflection;
using Infrastructure.Auditing.Abstractions;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Default implementation of IAuditConfigurator using attributes and options.
/// </summary>
public sealed class DefaultAuditConfigurator : IAuditConfigurator
{
    private readonly AuditOptions _options;

    public DefaultAuditConfigurator(AuditOptions options)
    {
        _options = options;
    }

    public bool IsEntityIncluded(Type entityType)
    {
        // Check for explicit Auditable attribute
        if (entityType.GetCustomAttribute<AuditableAttribute>() != null)
            return true;

        // Use predicate from options
        return _options.IncludeEntityPredicate(entityType);
    }

    public bool IsFieldIncluded(Type entityType, string fieldName)
    {
        // Check excluded fields from options
        if (_options.ExcludedFields.TryGetValue(entityType, out var excludedSet) && 
            excludedSet.Contains(fieldName))
            return false;

        // Check for AuditIgnore attribute
        var property = entityType.GetProperty(fieldName);
        if (property?.GetCustomAttribute<AuditIgnoreAttribute>() != null)
            return false;

        return true;
    }

    public bool IsSensitive(Type entityType, string fieldName)
    {
        var property = entityType.GetProperty(fieldName);
        return property?.GetCustomAttribute<SensitiveAttribute>() != null;
    }

    public AuditOperation ResolveOperation(object entryState, bool isPartialUpdate)
    {
        var stateString = entryState.ToString() ?? string.Empty;
        
        return stateString switch
        {
            "Added" or "EntityState.Added" => AuditOperation.Create,
            "Modified" or "EntityState.Modified" when isPartialUpdate => AuditOperation.Patch,
            "Modified" or "EntityState.Modified" => AuditOperation.Update,
            "Deleted" or "EntityState.Deleted" => AuditOperation.Delete,
            _ => AuditOperation.Update
        };
    }
}

