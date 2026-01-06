using Infrastructure.Auditing.Abstractions;
using System.Reflection;
using System.Text.Json;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Computes field-level differences between two entity states.
/// </summary>
public sealed class ChangeDiffer
{
    private readonly IAuditConfigurator _configurator;
    private readonly IAuditValueMasker _masker;
    private readonly AuditOptions _options;

    public ChangeDiffer(
        IAuditConfigurator configurator,
        IAuditValueMasker masker,
        AuditOptions options)
    {
        _configurator = configurator;
        _masker = masker;
        _options = options;
    }

    public IReadOnlyCollection<AuditChange> ComputeChanges(
        Type entityType,
        object? before,
        object? after,
        IEnumerable<string>? modifiedProperties = null)
    {
        var changes = new List<AuditChange>();
        var properties = entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            if (!_configurator.IsFieldIncluded(entityType, property.Name))
                continue;

            // For Patch operations, only include modified properties
            if (modifiedProperties != null && !modifiedProperties.Contains(property.Name))
                continue;

            var beforeValue = before != null ? property.GetValue(before) : null;
            var afterValue = after != null ? property.GetValue(after) : null;

            // Skip if values are equal
            if (AreEqual(beforeValue, afterValue))
                continue;

            var isSensitive = _configurator.IsSensitive(entityType, property.Name);
            var oldValue = _masker.Mask(entityType, property.Name, beforeValue);
            var newValue = _masker.Mask(entityType, property.Name, afterValue);

            changes.Add(new AuditChange(
                Field: property.Name,
                OldValue: oldValue,
                NewValue: newValue,
                DataType: property.PropertyType.Name,
                IsSensitive: isSensitive
            ));
        }

        return changes;
    }

    private static bool AreEqual(object? a, object? b)
    {
        if (a == null && b == null)
            return true;
        if (a == null || b == null)
            return false;

        // Handle common types
        if (a is DateTime dt1 && b is DateTime dt2)
            return dt1 == dt2;
        if (a is DateTimeOffset dto1 && b is DateTimeOffset dto2)
            return dto1 == dto2;
        if (a is Guid g1 && b is Guid g2)
            return g1 == g2;

        // For collections and complex types, serialize and compare
        if (a.GetType().IsClass && a.GetType() != typeof(string))
        {
            try
            {
                var jsonA = JsonSerializer.Serialize(a);
                var jsonB = JsonSerializer.Serialize(b);
                return jsonA == jsonB;
            }
            catch
            {
                return a.Equals(b);
            }
        }

        return a.Equals(b);
    }
}

