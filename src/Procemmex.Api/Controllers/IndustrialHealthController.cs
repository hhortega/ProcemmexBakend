using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Procemmex.Api;
using Procemmex.Infrastructure.Persistence;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/health/industrial")]
public sealed class IndustrialHealthController(IndustrialDbContext db, WorkerHeartbeatState workerHeartbeat) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken ct)
    {
        var database = await db.Database.CanConnectAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var workerOnline = workerHeartbeat.IsOnline(now, TimeSpan.FromSeconds(15));
        var enabledServers = await db.OpcServers.AsNoTracking()
            .Where(x => x.IsEnabled)
            .Select(x => new { x.Id, x.Name, x.EndpointUrl })
            .ToListAsync(ct);
        var opcServers = await Task.WhenAll(enabledServers.Select(x => ProbeOpcServerAsync(x.Id, x.Name, x.EndpointUrl, ct)));
        var servers = enabledServers.Count;
        var enabledTags = await db.OpcTags.AsNoTracking()
            .Where(x => x.IsEnabled)
            .Select(x => new { x.Id, x.Name, x.NodeId })
            .ToListAsync(ct);
        var runtimeTags = workerHeartbeat.Tags.ToDictionary(x => x.TagId);
        var opcTags = enabledTags.Select(tag =>
        {
            runtimeTags.TryGetValue(tag.Id, out var runtime);
            return new
            {
                tag.Id,
                tag.Name,
                tag.NodeId,
                connected = workerOnline && runtime?.Connected == true,
                isGoodQuality = workerOnline && runtime?.IsGoodQuality == true,
                lastValueAt = runtime?.LastValueAt
            };
        }).ToList();
        var tags = enabledTags.Count;
        var latestReading = await db.TagReadings.AsNoTracking().OrderByDescending(x => x.ReceivedAt).Select(x => (DateTimeOffset?)x.ReceivedAt).FirstOrDefaultAsync(ct);
        var machines = await db.Machines.AsNoTracking().Where(x => x.IsActive).Select(x => new { x.Id, x.Code, x.Name, x.LastCommunicationAt, x.CommunicationTimeoutSeconds }).ToListAsync(ct);
        var stale = machines.Where(x => !x.LastCommunicationAt.HasValue || now - x.LastCommunicationAt > TimeSpan.FromSeconds(x.CommunicationTimeoutSeconds)).Select(x => new { x.Id, x.Code, x.Name, x.LastCommunicationAt }).ToList();
        var healthy = database && servers > 0 && tags > 0 && stale.Count == 0;
        var result = new { status = healthy && workerOnline ? "Healthy" : database ? "Degraded" : "Unhealthy", checkedAt = now, database, workerOnline, workerLastSeenAt = workerHeartbeat.LastSeenAt, enabledOpcServers = servers, enabledOpcTags = tags, latestTagReadingAt = latestReading, opcServers, opcTags, staleMachines = stale };
        return database ? Ok(result) : StatusCode(StatusCodes.Status503ServiceUnavailable, result);
    }

    private static async Task<object> ProbeOpcServerAsync(Guid id, string name, string endpointUrl, CancellationToken ct)
    {
        if (!Uri.TryCreate(endpointUrl, UriKind.Absolute, out var endpoint) || string.IsNullOrWhiteSpace(endpoint.Host) || endpoint.Port <= 0)
            return new { id, name, endpointUrl, reachable = false, latencyMs = (long?)null, error = "Endpoint OPC UA inválido." };

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, timeout.Token);
            Exception? lastError = null;
            foreach (var address in addresses.OrderBy(x => x.AddressFamily == AddressFamily.InterNetwork ? 0 : 1))
            {
                try
                {
                    using var client = new TcpClient(address.AddressFamily);
                    await client.ConnectAsync(address, endpoint.Port, timeout.Token);
                    stopwatch.Stop();
                    return new { id, name, endpointUrl, reachable = true, latencyMs = (long?)stopwatch.ElapsedMilliseconds, error = (string?)null };
                }
                catch (Exception exception) when (exception is SocketException or InvalidOperationException)
                {
                    lastError = exception;
                }
            }

            return new { id, name, endpointUrl, reachable = false, latencyMs = (long?)null, error = lastError?.Message ?? "El host no tiene direcciones disponibles." };
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return new { id, name, endpointUrl, reachable = false, latencyMs = (long?)null, error = "Tiempo de conexión agotado." };
        }
        catch (Exception exception) when (exception is SocketException or InvalidOperationException)
        {
            return new { id, name, endpointUrl, reachable = false, latencyMs = (long?)null, error = exception.Message };
        }
    }
}
