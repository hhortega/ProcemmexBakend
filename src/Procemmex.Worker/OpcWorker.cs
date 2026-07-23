using System.Net.Http.Json;
using Procemmex.Application;
using Procemmex.Infrastructure.Opc;

namespace Procemmex.Worker;

public sealed class OpcWorker(IOpcMonitoringService monitoring, ILogger<OpcWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) { logger.LogInformation("Worker OPC UA iniciado."); await monitoring.RunAsync(stoppingToken); }
}
public sealed class ApiRealtimeNotifier(IHttpClientFactory clients, IConfiguration config, ILogger<ApiRealtimeNotifier> logger) : IRealtimeNotifier
{
    public async Task SendAsync(string eventName, object payload, CancellationToken ct = default) { try { using var request = new HttpRequestMessage(HttpMethod.Post, "/api/internal/realtime") { Content = JsonContent.Create(new { eventName, payload }) }; request.Headers.Add("X-Internal-Key", config["Api:InternalKey"]); using var response = await clients.CreateClient("internal-api").SendAsync(request, ct); if (!response.IsSuccessStatusCode) logger.LogWarning("API rechazó evento {Event}: {Status}", eventName, response.StatusCode); } catch (Exception ex) when (!ct.IsCancellationRequested) { logger.LogWarning(ex, "No se pudo publicar {Event} a SignalR; los datos sí permanecen en SQL.", eventName); } }
}

public sealed class WorkerHeartbeatService(IHttpClientFactory clients, IConfiguration config, ILogger<WorkerHeartbeatService> logger, OpcRuntimeStatus runtimeStatus) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/api/internal/worker-heartbeat")
                {
                    Content = JsonContent.Create(new { tags = runtimeStatus.Snapshot() })
                };
                request.Headers.Add("X-Internal-Key", config["Api:InternalKey"]);
                using var response = await clients.CreateClient("internal-api").SendAsync(request, stoppingToken);
                if (!response.IsSuccessStatusCode)
                    logger.LogWarning("API rechazó heartbeat del Worker OPC: {Status}", response.StatusCode);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "No fue posible enviar el heartbeat del Worker OPC.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
