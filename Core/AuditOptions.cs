using System.Collections.Concurrent;
using System.Reflection;
using Infrastructure.Auditing.Abstractions;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Attribute to mark entities as auditable.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AuditableAttribute : Attribute;

/// <summary>
/// Attribute to exclude fields from auditing.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class AuditIgnoreAttribute : Attribute;

/// <summary>
/// Attribute to mark fields as containing sensitive data.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class SensitiveAttribute : Attribute;

/// <summary>
/// Configuration options for the auditing system.
/// </summary>
public sealed class AuditOptions
{
    /// <summary>
    /// Predicate to determine if an entity type should be audited.
    /// </summary>
    public Func<Type, bool> IncludeEntityPredicate { get; set; } = _ => true;

    /// <summary>
    /// Resolves the entity name from its type.
    /// </summary>
    public Func<Type, string> EntityNameResolver { get; set; } = t => t.Name;

    /// <summary>
    /// Resolves the entity ID from an entity instance.
    /// </summary>
    public Func<object, string> EntityIdResolver { get; set; } = e =>
    {
        var idProperty = e.GetType().GetProperty("Id") 
            ?? e.GetType().GetProperty("ID")
            ?? e.GetType().GetProperties().FirstOrDefault(p => 
                p.Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) ||
                p.Name.EndsWith("ID", StringComparison.OrdinalIgnoreCase));
        
        return idProperty?.GetValue(e)?.ToString()
            ?? throw new InvalidOperationException($"No Id property found on {e.GetType().Name}");
    };

    /// <summary>
    /// Fields to exclude from auditing by entity type.
    /// </summary>
    public ConcurrentDictionary<Type, HashSet<string>> ExcludedFields { get; } = new();
}

