namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Masks sensitive values in audit events.
/// </summary>
public interface IAuditValueMasker
{
    /// <summary>
    /// Masks a value if it's sensitive.
    /// </summary>
    string? Mask(Type entityType, string fieldName, object? value);
}

