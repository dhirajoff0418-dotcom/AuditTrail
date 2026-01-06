using Infrastructure.Auditing.Abstractions;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Infrastructure.Auditing.AspNetCore;

/// <summary>
/// Provides audit context from HTTP request information.
/// </summary>
public sealed class HttpAuditContextProvider : IAuditContextProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpAuditContextProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public AuditContext Get()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        
        if (httpContext == null)
        {
            // Fallback for non-HTTP contexts (background jobs, etc.)
            return new AuditContext(
                ActorId: "system",
                ActorName: "System",
                TenantId: null,
                CorrelationId: Guid.NewGuid().ToString(),
                RequestId: null,
                Ip: null,
                UserAgent: null,
                TimestampUtc: DateTimeOffset.UtcNow
            );
        }

        var user = httpContext.User;
        var actorId = user.FindFirstValue(ClaimTypes.NameIdentifier) 
            ?? user.FindFirstValue("sub") 
            ?? "anonymous";
        var actorName = user.FindFirstValue(ClaimTypes.Name) 
            ?? user.FindFirstValue("name") 
            ?? "Anonymous User";
        var tenantId = user.FindFirstValue("tenant_id") 
            ?? httpContext.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        
        var correlationId = httpContext.TraceIdentifier 
            ?? httpContext.Request.Headers["X-Correlation-Id"].FirstOrDefault() 
            ?? Guid.NewGuid().ToString();
        
        var requestId = httpContext.Request.Headers["X-Request-Id"].FirstOrDefault();
        var ip = httpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = httpContext.Request.Headers["User-Agent"].FirstOrDefault();

        return new AuditContext(
            ActorId: actorId,
            ActorName: actorName,
            TenantId: tenantId,
            CorrelationId: correlationId,
            RequestId: requestId,
            Ip: ip,
            UserAgent: userAgent,
            TimestampUtc: DateTimeOffset.UtcNow
        );
    }
}

