using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Procemmex.Api;

public sealed record OpcTagHeartbeat(Guid TagId, bool Connected, bool IsGoodQuality, DateTimeOffset? LastValueAt);
public sealed record WorkerHeartbeatRequest(IReadOnlyCollection<OpcTagHeartbeat>? Tags);

public sealed class WorkerHeartbeatState
{
    private long _lastSeenUnixMilliseconds;
    private readonly object _sync = new();
    private IReadOnlyCollection<OpcTagHeartbeat> _tags = Array.Empty<OpcTagHeartbeat>();

    public DateTimeOffset? LastSeenAt
    {
        get
        {
            var value = Interlocked.Read(ref _lastSeenUnixMilliseconds);
            return value == 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(value);
        }
    }

    public IReadOnlyCollection<OpcTagHeartbeat> Tags
    {
        get { lock (_sync) return _tags.ToArray(); }
    }

    public void Register(IReadOnlyCollection<OpcTagHeartbeat>? tags)
    {
        Interlocked.Exchange(ref _lastSeenUnixMilliseconds, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        lock (_sync) _tags = tags?.ToArray() ?? Array.Empty<OpcTagHeartbeat>();
    }

    public bool IsOnline(DateTimeOffset now, TimeSpan timeout) =>
        LastSeenAt is { } lastSeen && now - lastSeen <= timeout;
}

[ApiController, Route("api/internal/worker-heartbeat")]
public sealed class WorkerHeartbeatController(WorkerHeartbeatState heartbeat, IConfiguration configuration) : ControllerBase
{
    [AllowAnonymous, HttpPost]
    public IActionResult Register([FromBody] WorkerHeartbeatRequest request)
    {
        var expected = configuration["InternalApi:Key"];
        if (string.IsNullOrWhiteSpace(expected) || Request.Headers["X-Internal-Key"] != expected)
            return Unauthorized();

        heartbeat.Register(request.Tags);
        return NoContent();
    }
}
