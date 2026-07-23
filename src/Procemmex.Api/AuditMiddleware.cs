using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using Procemmex.Domain;
using Procemmex.Infrastructure.Persistence;

namespace Procemmex.Api;

public sealed class AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IndustrialDbContext db)
    {
        var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        context.Response.Headers["X-Correlation-ID"] = correlationId;
        using var scope = logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId });
        var isWrite = context.Request.Method is "POST" or "PUT" or "PATCH" or "DELETE";
        var auditable = isWrite && !context.Request.Path.StartsWithSegments("/api/internal-events");
        var payload = auditable ? await ReadSanitizedBodyAsync(context.Request) : null;
        await next(context);
        if (!auditable) return;
        try
        {
            Guid? userId = Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : null;
            db.AuditLogs.Add(new AuditLog { UserId = userId, UserName = context.User.Identity?.Name ?? "Sistema", Role = context.User.FindFirstValue(ClaimTypes.Role) ?? "Sistema", Method = context.Request.Method, Path = context.Request.Path, StatusCode = context.Response.StatusCode, Payload = payload, IpAddress = context.Connection.RemoteIpAddress?.ToString(), CorrelationId = correlationId, OccurredAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync(context.RequestAborted);
        }
        catch (Exception error) { logger.LogError(error, "No fue posible persistir la auditoría de {Method} {Path}", context.Request.Method, context.Request.Path); }
    }

    private static async Task<string?> ReadSanitizedBodyAsync(HttpRequest request)
    {
        if (request.ContentLength is null or 0) return null;
        request.EnableBuffering();
        using var reader = new StreamReader(request.Body, Encoding.UTF8, false, 1024, true);
        var body = await reader.ReadToEndAsync(); request.Body.Position = 0;
        if (string.IsNullOrWhiteSpace(body)) return null;
        try { var node = JsonNode.Parse(body); Redact(node); var result = node?.ToJsonString(); return result?.Length > 8000 ? result[..8000] : result; }
        catch { return "[cuerpo no JSON omitido]"; }
    }

    private static void Redact(JsonNode? node)
    {
        if (node is JsonObject obj) foreach (var key in obj.Select(x => x.Key).ToList()) { if (key.Contains("password", StringComparison.OrdinalIgnoreCase) || key.Contains("token", StringComparison.OrdinalIgnoreCase) || key.Contains("secret", StringComparison.OrdinalIgnoreCase)) obj[key] = "[REDACTADO]"; else Redact(obj[key]); }
        else if (node is JsonArray array) foreach (var child in array) Redact(child);
    }
}
