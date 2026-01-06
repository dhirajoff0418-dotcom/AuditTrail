namespace Infrastructure.Auditing.Abstractions;

/// <summary>
/// Provides before/after snapshots for entities when the data layer doesn't provide them.
/// </summary>
public interface IChangeSnapshotProvider
{
    /// <summary>
    /// Gets before and after snapshots for an entity.
    /// </summary>
    Task<(object? Before, object? After)> GetSnapshotsAsync(
        Type entityType,
        string entityId,
        Func<Task<object?>> readAfter,
        CancellationToken cancellationToken = default);
}

