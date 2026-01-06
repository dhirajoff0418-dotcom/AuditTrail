namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Represents a single field-level change in an audit event.
/// </summary>
public sealed record AuditChange(
    string Field,
    string? OldValue,
    string? NewValue,
    string? DataType,
    bool IsSensitive);

