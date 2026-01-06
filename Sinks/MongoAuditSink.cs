using Infrastructure.Auditing.Abstractions;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using System.Text.Json;

namespace Infrastructure.Auditing.Sinks;

/// <summary>
/// MongoDB-based audit sink.
/// </summary>
public sealed class MongoAuditSink : IAuditSink
{
    private readonly IMongoCollection<MongoAuditRecord> _collection;
    private readonly ILogger<MongoAuditSink> _logger;

    public MongoAuditSink(
        IMongoDatabase mongoDatabase,
        string collectionName = "audit_events",
        ILogger<MongoAuditSink>? logger = null)
    {
        _collection = mongoDatabase.GetCollection<MongoAuditRecord>(collectionName);
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<MongoAuditSink>.Instance;
        
        // Create indexes
        _ = Task.Run(async () =>
        {
            try
            {
                var indexKeys = Builders<MongoAuditRecord>.IndexKeys;
                var indexModel = new CreateIndexModel<MongoAuditRecord>(
                    indexKeys.Combine(
                        indexKeys.Ascending(x => x.EntityType),
                        indexKeys.Ascending(x => x.EntityId)
                    ));
                await _collection.Indexes.CreateOneAsync(indexModel);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create indexes");
            }
        });
    }

    public async Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Writing audit event to MongoDB: {EntityType} {EntityId} {Operation}", 
                auditEvent.EntityType, auditEvent.EntityId, auditEvent.Operation);
            
            var record = new MongoAuditRecord
            {
                Id = Guid.NewGuid().ToString(),
                EntityType = auditEvent.EntityType,
                EntityId = auditEvent.EntityId,
                Operation = auditEvent.Operation.ToString(),
                ActorId = auditEvent.Context.ActorId,
                ActorName = auditEvent.Context.ActorName,
                TenantId = auditEvent.Context.TenantId,
                CorrelationId = auditEvent.Context.CorrelationId,
                RequestId = auditEvent.Context.RequestId,
                Ip = auditEvent.Context.Ip,
                UserAgent = auditEvent.Context.UserAgent,
                TimestampUtc = auditEvent.Context.TimestampUtc,
                Changes = auditEvent.Changes.Select(c => new MongoAuditChange
                {
                    Field = c.Field,
                    OldValue = c.OldValue,
                    NewValue = c.NewValue,
                    DataType = c.DataType,
                    IsSensitive = c.IsSensitive
                }).ToList(),
                Metadata = auditEvent.Metadata.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
            };

            await _collection.InsertOneAsync(record, cancellationToken: cancellationToken);
            _logger.LogInformation("Successfully wrote audit event to MongoDB with ID: {Id}", record.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write audit event to MongoDB: {Message}. StackTrace: {StackTrace}", 
                ex.Message, ex.StackTrace);
            throw;
        }
    }
}

/// <summary>
/// MongoDB document for audit records.
/// </summary>
public class MongoAuditRecord
{
    public string Id { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string ActorId { get; set; } = string.Empty;
    public string? ActorName { get; set; }
    public string? TenantId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string? RequestId { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset TimestampUtc { get; set; }
    public List<MongoAuditChange> Changes { get; set; } = new();
    public Dictionary<string, object?> Metadata { get; set; } = new();
}

/// <summary>
/// MongoDB document for audit changes.
/// </summary>
public class MongoAuditChange
{
    public string Field { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? DataType { get; set; }
    public bool IsSensitive { get; set; }
}

