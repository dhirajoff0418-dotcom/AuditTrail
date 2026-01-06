using Infrastructure.Auditing.Abstractions;
using Infrastructure.Auditing.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Infrastructure.Auditing.EF;

/// <summary>
/// EF Core interceptor that captures entity changes and creates audit events.
/// </summary>
public sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly AuditEventFactory _eventFactory;
    private readonly IAuditPipeline _pipeline;
    private readonly IAuditConfigurator _configurator;
    private readonly AuditOptions _options;
    private readonly ILogger<AuditSaveChangesInterceptor> _logger;
    private readonly ConcurrentDictionary<EntityEntry, object?> _originalValues = new();

    public AuditSaveChangesInterceptor(
        AuditEventFactory eventFactory,
        IAuditPipeline pipeline,
        IAuditConfigurator configurator,
        AuditOptions options,
        ILogger<AuditSaveChangesInterceptor> logger)
    {
        _eventFactory = eventFactory;
        _pipeline = pipeline;
        _configurator = configurator;
        _options = options;
        _logger = logger;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureOriginalValues(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureOriginalValues(eventData.Context);
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (result > 0 && eventData.Context != null)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await ProcessAuditEventsAsync(eventData.Context);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing audit events");
                }
            });
        }

        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (result > 0 && eventData.Context != null)
        {
            // Process audit events asynchronously but don't wait
            _ = Task.Run(async () =>
            {
                try
                {
                    _logger.LogInformation("Processing audit events for {Result} changes", result);
                    await ProcessAuditEventsAsync(eventData.Context);
                    _logger.LogInformation("Audit events processed successfully");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing audit events: {Message}", ex.Message);
                }
            }, cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    private void CaptureOriginalValues(DbContext? context)
    {
        if (context == null)
            return;

        _originalValues.Clear();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
            {
                var entityType = entry.Entity.GetType();
                if (!_configurator.IsEntityIncluded(entityType))
                    continue;

                // Create a snapshot of original values
                var original = Activator.CreateInstance(entityType);
                if (original == null)
                    continue;

                foreach (var property in entry.OriginalValues.Properties)
                {
                    var originalValue = entry.OriginalValues[property];
                    var prop = entityType.GetProperty(property.Name);
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(original, originalValue);
                    }
                }

                _originalValues[entry] = original;
            }
        }
    }

    private async Task ProcessAuditEventsAsync(DbContext context)
    {
        var events = new List<AuditEvent>();

        _logger.LogInformation("Processing audit events. ChangeTracker entries: {Count}", 
            context.ChangeTracker.Entries().Count());

        foreach (var entry in context.ChangeTracker.Entries())
        {
            var entityType = entry.Entity.GetType();
            
            _logger.LogDebug("Checking entity type: {EntityType}, State: {State}", 
                entityType.Name, entry.State);
            
            // Skip if entity is not included
            if (!_configurator.IsEntityIncluded(entityType))
            {
                _logger.LogDebug("Entity {EntityType} is not included in auditing", entityType.Name);
                continue;
            }

            var state = entry.State;
            if (state == EntityState.Detached || state == EntityState.Unchanged)
            {
                _logger.LogDebug("Skipping entity {EntityType} - State: {State}", entityType.Name, state);
                continue;
            }

            object? before = null;
            object? after = null;
            IEnumerable<string>? modifiedProperties = null;

            if (state == EntityState.Added)
            {
                after = entry.Entity;
            }
            else if (state == EntityState.Modified)
            {
                _originalValues.TryGetValue(entry, out before);
                after = entry.Entity;
                
                // Get modified properties for Patch detection
                modifiedProperties = entry.Properties
                    .Where(p => p.IsModified)
                    .Select(p => p.Metadata.Name)
                    .ToList();
            }
            else if (state == EntityState.Deleted)
            {
                before = entry.Entity;
                _originalValues.TryGetValue(entry, out before);
            }

            var operation = _configurator.ResolveOperation(state, 
                modifiedProperties != null && modifiedProperties.Any() && 
                modifiedProperties.Count() < GetTotalPropertyCount(entityType));

            var auditEvent = _eventFactory.CreateEvent(
                entityType,
                before,
                after,
                operation,
                modifiedProperties
            );

            events.Add(auditEvent);
        }

        if (events.Any())
        {
            _logger.LogInformation("Dispatching {Count} audit events to pipeline", events.Count);
            await _pipeline.DispatchAsync(events);
            _logger.LogInformation("Audit events dispatched successfully");
        }
        else
        {
            _logger.LogWarning("No audit events generated from changes");
        }

        _originalValues.Clear();
    }

    private static int GetTotalPropertyCount(Type entityType)
    {
        return entityType.GetProperties().Length;
    }
}

