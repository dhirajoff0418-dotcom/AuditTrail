using Infrastructure.Auditing.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Infrastructure.Auditing.Sinks;

/// <summary>
/// EF Core-based audit sink that stores audit events in a database table.
/// </summary>
public sealed class EfAuditSink : IAuditSink
{
    private readonly IDbContextFactory<AuditDbContext> _dbContextFactory;
    private readonly ILogger<EfAuditSink> _logger;

    public EfAuditSink(
        IDbContextFactory<AuditDbContext> dbContextFactory,
        ILogger<EfAuditSink> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            
            var auditRecord = new AuditRecord
            {
                Id = Guid.NewGuid(),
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
                Changes = JsonSerializer.Serialize(auditEvent.Changes),
                Metadata = JsonSerializer.Serialize(auditEvent.Metadata)
            };

            context.AuditRecords.Add(auditRecord);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write audit event to database");
            throw;
        }
    }
}

/// <summary>
/// DbContext for audit records.
/// </summary>
public class AuditDbContext : DbContext
{
    public AuditDbContext(DbContextOptions<AuditDbContext> options) : base(options)
    {
    }

    public DbSet<AuditRecord> AuditRecords { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditRecord>(entity =>
        {
            entity.ToTable("AuditEvents");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
            entity.HasIndex(e => e.TimestampUtc);
            entity.HasIndex(e => e.ActorId);
            entity.HasIndex(e => e.CorrelationId);
            entity.Property(e => e.Changes).HasColumnType("nvarchar(max)");
            entity.Property(e => e.Metadata).HasColumnType("nvarchar(max)");
        });
    }
}

/// <summary>
/// Database entity for audit records.
/// </summary>
public class AuditRecord
{
    public Guid Id { get; set; }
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
    public string Changes { get; set; } = string.Empty;
    public string Metadata { get; set; } = string.Empty;
}

