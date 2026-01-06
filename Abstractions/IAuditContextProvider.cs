namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Provides audit context information for the current execution context.
/// </summary>
public interface IAuditContextProvider
{
    /// <summary>
    /// Gets the current audit context.
    /// </summary>
    AuditContext Get();
}

