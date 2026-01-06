using Infrastructure.Auditing.Abstractions;
using Infrastructure.Auditing.Core;
using Microsoft.Extensions.Logging;
using System.Data;

namespace Infrastructure.Auditing.Dapper;

/// <summary>
/// Generic repository interface for Dapper-based repositories.
/// </summary>
public interface IRepository<TEntity, TKey> where TEntity : class
{
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);
    Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task DeleteAsync(TKey id, CancellationToken cancellationToken = default);
    Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Decorator that adds auditing to Dapper repositories.
/// </summary>
public sealed class AuditedDapperRepository<TEntity, TKey> : IRepository<TEntity, TKey> 
    where TEntity : class
{
    private readonly IRepository<TEntity, TKey> _inner;
    private readonly AuditEventFactory _eventFactory;
    private readonly IAuditPipeline _pipeline;
    private readonly IAuditConfigurator _configurator;
    private readonly AuditOptions _options;
    private readonly ILogger<AuditedDapperRepository<TEntity, TKey>> _logger;

    public AuditedDapperRepository(
        IRepository<TEntity, TKey> inner,
        AuditEventFactory eventFactory,
        IAuditPipeline pipeline,
        IAuditConfigurator configurator,
        AuditOptions options,
        ILogger<AuditedDapperRepository<TEntity, TKey>> logger)
    {
        _inner = inner;
        _eventFactory = eventFactory;
        _pipeline = pipeline;
        _configurator = configurator;
        _options = options;
        _logger = logger;
    }

    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        return await _inner.GetByIdAsync(id, cancellationToken);
    }

    public async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        var result = await _inner.CreateAsync(entity, cancellationToken);
        
        var entityType = typeof(TEntity);
        if (_configurator.IsEntityIncluded(entityType))
        {
            var auditEvent = _eventFactory.CreateEvent(
                entityType,
                before: null,
                after: result,
                AuditOperation.Create
            );
            
            await _pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
        }
        
        return result;
    }

    public async Task<TEntity> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        var entityType = typeof(TEntity);
        object? before = null;
        
        if (_configurator.IsEntityIncluded(entityType))
        {
            var entityId = _options.EntityIdResolver(entity);
            before = await _inner.GetByIdAsync((TKey)Convert.ChangeType(entityId, typeof(TKey)), cancellationToken);
        }
        
        var result = await _inner.UpdateAsync(entity, cancellationToken);
        
        if (_configurator.IsEntityIncluded(entityType))
        {
            var auditEvent = _eventFactory.CreateEvent(
                entityType,
                before,
                after: result,
                AuditOperation.Update
            );
            
            await _pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
        }
        
        return result;
    }

    public async Task DeleteAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var entityType = typeof(TEntity);
        object? before = null;
        
        if (_configurator.IsEntityIncluded(entityType))
        {
            before = await _inner.GetByIdAsync(id, cancellationToken);
        }
        
        await _inner.DeleteAsync(id, cancellationToken);
        
        if (_configurator.IsEntityIncluded(entityType) && before != null)
        {
            var auditEvent = _eventFactory.CreateEvent(
                entityType,
                before,
                after: null,
                AuditOperation.Delete
            );
            
            await _pipeline.DispatchAsync(new[] { auditEvent }, cancellationToken);
        }
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _inner.GetAllAsync(cancellationToken);
    }
}

