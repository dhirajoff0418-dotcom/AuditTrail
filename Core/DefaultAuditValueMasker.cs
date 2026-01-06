using Infrastructure.Auditing.Abstractions;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Default implementation that masks sensitive values.
/// </summary>
public sealed class DefaultAuditValueMasker : IAuditValueMasker
{
    private readonly IAuditConfigurator _configurator;

    public DefaultAuditValueMasker(IAuditConfigurator configurator)
    {
        _configurator = configurator;
    }

    public string? Mask(Type entityType, string fieldName, object? value)
    {
        if (value == null)
            return null;

        if (!_configurator.IsSensitive(entityType, fieldName))
            return SerializeValue(value);

        // Mask sensitive values
        var stringValue = value.ToString();
        if (string.IsNullOrEmpty(stringValue))
            return stringValue;

        // For short strings, mask all characters
        if (stringValue.Length <= 4)
            return "****";

        // For longer strings, show first 2 and last 2 characters
        return $"{stringValue[..2]}****{stringValue[^2..]}";
    }

    private static string SerializeValue(object value)
    {
        return value switch
        {
            string s => s,
            DateTime dt => dt.ToString("O"),
            DateTimeOffset dto => dto.ToString("O"),
            Guid g => g.ToString(),
            _ => value.ToString() ?? string.Empty
        };
    }
}

