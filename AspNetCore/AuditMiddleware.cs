using Microsoft.AspNetCore.Http;

namespace Infrastructure.Auditing.AspNetCore;

/// <summary>
/// Middleware to ensure audit context is available for the request.
/// </summary>
public sealed class AuditMiddleware
{
    private readonly RequestDelegate _next;

    public AuditMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Ensure correlation ID is set
        if (string.IsNullOrEmpty(context.TraceIdentifier))
        {
            context.TraceIdentifier = Guid.NewGuid().ToString();
        }

        await _next(context);
    }
}

