using Microsoft.AspNetCore.Mvc;
using Procemmex.Domain;

namespace Procemmex.Api;

public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task Invoke(HttpContext context) { try { await next(context); } catch (Exception ex) { logger.LogError(ex, "Error procesando {Method} {Path}", context.Request.Method, context.Request.Path); var status = ex switch { KeyNotFoundException => 404, DomainException => 400, ArgumentException => 400, _ => 500 }; context.Response.StatusCode = status; context.Response.ContentType = "application/problem+json"; await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = status == 500 ? "Error interno" : ex.Message, Detail = status == 500 ? "Ocurrió un error inesperado. Consulte los logs." : ex.Message }); } }
}
