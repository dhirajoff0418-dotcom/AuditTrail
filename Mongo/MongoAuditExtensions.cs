using Infrastructure.Auditing.Abstractions;
using Infrastructure.Auditing.Core;
using MongoDB.Driver;

namespace Infrastructure.Auditing.Mongo;

/// <summary>
/// Extension methods for MongoDB collections to automatically audit operations.
/// </summary>
public static class MongoAuditExtensions
{
    /// <summary>
    /// Inserts a document and automatically creates an audit event.
    /// </summary>
    public static async Task<T> InsertOneWithAuditAsync<T>(
        this IMongoCollection<T> collection,
        T document,
        AuditEventFactory eventFactory,
        IAuditPipeline pipeline,
        IAuditConfigurator configurator,
        InsertOneOptions? options = null,
        CancellationToken cancellationToken = default) where T : class
    {
        await collection.InsertOneAsync(document, options, cancellationToken);

        if (configurator.IsEntityIncluded(typeof(T)))
        {
            try
            {
                var auditEvent = eventFactory.CreateEvent(
                    typeof(T),
                    before: null,
                    after: document,
                    AuditOperation.Create
                );
                await pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
            }
            catch (Exception ex)
            {
                // Log but don't fail the operation
                System.Diagnostics.Debug.WriteLine($"Audit error: {ex.Message}");
            }
        }

        return document;
    }

    /// <summary>
    /// Replaces a document and automatically creates an audit event.
    /// </summary>
    public static async Task<ReplaceOneResult> ReplaceOneWithAuditAsync<T>(
        this IMongoCollection<T> collection,
        FilterDefinition<T> filter,
        T replacement,
        AuditEventFactory eventFactory,
        IAuditPipeline pipeline,
        IAuditConfigurator configurator,
        ReplaceOptions? options = null,
        CancellationToken cancellationToken = default) where T : class
    {
        // Get before state
        var before = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        var result = await collection.ReplaceOneAsync(filter, replacement, options, cancellationToken);

        if (result.ModifiedCount > 0 && configurator.IsEntityIncluded(typeof(T)) && before != null)
        {
            try
            {
                var auditEvent = eventFactory.CreateEvent(
                    typeof(T),
                    before: before,
                    after: replacement,
                    AuditOperation.Update
                );
                await pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Audit error: {ex.Message}");
            }
        }

        return result;
    }

    /// <summary>
    /// Deletes a document and automatically creates an audit event.
    /// </summary>
    public static async Task<DeleteResult> DeleteOneWithAuditAsync<T>(
        this IMongoCollection<T> collection,
        FilterDefinition<T> filter,
        AuditEventFactory eventFactory,
        IAuditPipeline pipeline,
        IAuditConfigurator configurator,
        DeleteOptions? options = null,
        CancellationToken cancellationToken = default) where T : class
    {
        // Get before state
        var before = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        var result = await collection.DeleteOneAsync(filter, options, cancellationToken);

        if (result.DeletedCount > 0 && configurator.IsEntityIncluded(typeof(T)) && before != null)
        {
            try
            {
                var auditEvent = eventFactory.CreateEvent(
                    typeof(T),
                    before: before,
                    after: null,
                    AuditOperation.Delete
                );
                await pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Audit error: {ex.Message}");
            }
        }

        return result;
    }

    /// <summary>
    /// Updates a document and automatically creates an audit event.
    /// </summary>
    public static async Task<UpdateResult> UpdateOneWithAuditAsync<T>(
        this IMongoCollection<T> collection,
        FilterDefinition<T> filter,
        UpdateDefinition<T> update,
        AuditEventFactory eventFactory,
        IAuditPipeline pipeline,
        IAuditConfigurator configurator,
        UpdateOptions? options = null,
        CancellationToken cancellationToken = default) where T : class
    {
        // Get before state
        var before = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        var result = await collection.UpdateOneAsync(filter, update, options, cancellationToken);

        if (result.ModifiedCount > 0 && configurator.IsEntityIncluded(typeof(T)) && before != null)
        {
            try
            {
                // Get after state
                var after = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
                if (after != null)
                {
                    var auditEvent = eventFactory.CreateEvent(
                        typeof(T),
                        before: before,
                        after: after,
                        AuditOperation.Update
                    );
                    await pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Audit error: {ex.Message}");
            }
        }

        return result;
    }
}

