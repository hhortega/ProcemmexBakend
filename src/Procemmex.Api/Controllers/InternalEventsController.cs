using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Procemmex.Application;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/internal/realtime")]
public sealed class InternalEventsController(IRealtimeNotifier notifier, IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Publish(RealtimeEnvelope envelope, CancellationToken ct)
    {
        var expected = configuration["InternalApi:Key"];
        if (string.IsNullOrWhiteSpace(expected) || Request.Headers["X-Internal-Key"] != expected)
            return Unauthorized();

        await notifier.SendAsync(envelope.EventName, envelope.Payload, ct);
        return NoContent();
    }
}
public sealed record RealtimeEnvelope(string EventName, JsonElement Payload);
