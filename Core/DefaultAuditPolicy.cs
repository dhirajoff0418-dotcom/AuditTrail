using Infrastructure.Auditing.Abstractions;

namespace Infrastructure.Auditing.Core;

/// <summary>
/// Default audit policy that emits all events.
/// </summary>
public sealed class DefaultAuditPolicy : IAuditPolicy
{
    public bool ShouldEmit(AuditEvent auditEvent) => true;
}

