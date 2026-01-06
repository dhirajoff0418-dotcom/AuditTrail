namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Represents the context in which an audit event occurred, including actor information and request metadata.
/// </summary>
public sealed record AuditContext(
    string ActorId,
    string? ActorName,
    string? TenantId,
    string CorrelationId,
    string? RequestId,
    string? Ip,
    string? UserAgent,
    DateTimeOffset TimestampUtc);

