using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Infrastructure.Opc;

public sealed class KepwareOpcMonitoringService(IServiceScopeFactory scopes, ILogger<KepwareOpcMonitoringService> logger, OpcCounterDeltaTracker counters, OpcRuntimeStatus runtimeStatus, IOptions<OpcUaOptions> configuredOptions) : IOpcMonitoringService
{
    private readonly ConcurrentDictionary<Guid, bool> _running = new();
    private readonly ConcurrentDictionary<Guid, bool> _alarm = new();
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _lastGoodReading = new();

    public async Task RunAsync(CancellationToken ct)
    {
        var options = configuredOptions.Value; ValidateOptions(options); var initialDelay = TimeSpan.FromSeconds(options.ReconnectInitialDelaySeconds); var delay = initialDelay;
        while (!ct.IsCancellationRequested)
        {
            var sessions = new List<Session>();
            var subscribedTagIds = new HashSet<Guid>();
            try
            {
                using var scope = scopes.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<IIndustrialData>();
                var servers = db.OpcServers.Where(x => x.IsEnabled).ToList();
                if (servers.Count == 0) { logger.LogWarning("No hay servidores OPC UA habilitados."); await Task.Delay(TimeSpan.FromSeconds(30), ct); continue; }
                var config = await BuildConfigurationAsync(options, IsProduction(), logger, ct);
                if (!options.UseSecurity) logger.LogWarning("OPC UA conectado en modo None/None: la comunicación con Kepware no está cifrada ni autenticada mediante certificados.");
                foreach (var server in servers)
                {
                    var tags = db.OpcTags.Where(x => x.OpcServerId == server.Id && x.IsEnabled).ToList();
                    foreach (var tag in tags) subscribedTagIds.Add(tag.Id);
                    foreach (var counterTag in tags.Where(x => x.Purpose == OpcTagPurpose.GoodCounter))
                    {
                        var lastValue = db.TagReadings.Where(x => x.OpcTagId == counterTag.Id && x.IsGoodQuality).OrderByDescending(x => x.SourceTimestamp).Select(x => x.Value).FirstOrDefault();
                        if (long.TryParse(lastValue, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var persisted)) counters.Seed(counterTag.Id, persisted);
                    }
                    var endpointUrl = string.IsNullOrWhiteSpace(options.EndpointUrl) ? server.EndpointUrl : options.EndpointUrl; var endpointConfiguration = EndpointConfiguration.Create(config); endpointConfiguration.OperationTimeout = 15_000;
                    using var discovery = DiscoveryClient.Create(config, new Uri(endpointUrl), endpointConfiguration); var publishedEndpoints = await discovery.GetEndpointsAsync(null, ct); var endpoint = OpcUaConnectionPolicy.SelectEndpoint(publishedEndpoints, options); var configured = new ConfiguredEndpoint(null, endpoint, endpointConfiguration);
                    IUserIdentity identity = options.UseAnonymousLogin ? new UserIdentity() : new UserIdentity(options.Username, options.ProtectedPassword);
                    var session = await Session.Create(config, configured, false, false, $"Procemmex-{server.Name}", checked((uint)options.SessionTimeoutSeconds * 1000), identity, null); session.KeepAlive += (_, e) => { if (ServiceResult.IsBad(e.Status)) logger.LogWarning("KeepAlive OPC malo en {Server}: {Status}", server.Name, e.Status); }; sessions.Add(session);
                    var subscription = new Subscription(session.DefaultSubscription) { PublishingInterval = 500, KeepAliveCount = 10, LifetimeCount = 30, PublishingEnabled = true };
                    foreach (var tag in tags) { var item = new MonitoredItem(subscription.DefaultItem) { DisplayName = tag.Name, StartNodeId = tag.NodeId, AttributeId = Attributes.Value, SamplingInterval = tag.SamplingIntervalMs, QueueSize = 20, DiscardOldest = true, Handle = tag.Id, Filter = new DataChangeFilter { Trigger = DataChangeTrigger.StatusValueTimestamp, DeadbandType = (uint)DeadbandType.None, DeadbandValue = 0 } }; item.Notification += OnNotification; subscription.AddItem(item); }
                    session.AddSubscription(subscription); subscription.Create(); logger.LogInformation("Conectado a {Server}; {Count} tags suscritos.", server.EndpointUrl, tags.Count);
                }
                delay = initialDelay;
                while (!ct.IsCancellationRequested && sessions.All(x => x.Connected)) { await CheckCommunicationAsync(ct); await Task.Delay(TimeSpan.FromSeconds(5), ct); }
                if (!ct.IsCancellationRequested) throw new ServiceResultException(StatusCodes.BadCommunicationError, "Se perdió la sesión OPC UA.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception ex) { logger.LogError(ex, "Error OPC UA; reconexión en {Delay}.", delay); await Task.Delay(delay, ct); delay = TimeSpan.FromSeconds(Math.Min(options.ReconnectMaximumDelaySeconds, delay.TotalSeconds * 2)); }
            finally
            {
                runtimeStatus.MarkDisconnected(subscribedTagIds);
                foreach (var session in sessions) { try { session.Close(); session.Dispose(); } catch (Exception ex) { logger.LogDebug(ex, "Error cerrando sesión OPC."); } }
            }
        }
    }
    private async void OnNotification(MonitoredItem item, MonitoredItemNotificationEventArgs args)
    {
        try { foreach (var value in item.DequeueValues()) await ProcessValueAsync((Guid)item.Handle, value); }
        catch (Exception ex) { logger.LogError(ex, "No fue posible procesar el tag {Tag}.", item.DisplayName); }
    }
    private async Task ProcessValueAsync(Guid tagId, DataValue value)
    {
        using var scope = scopes.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<IIndustrialData>(); var realtime = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>(); var tag = db.OpcTags.FirstOrDefault(x => x.Id == tagId); if (tag is null) return;
        var at = value.SourceTimestamp == DateTime.MinValue ? DateTimeOffset.UtcNow : new DateTimeOffset(DateTime.SpecifyKind(value.SourceTimestamp, DateTimeKind.Utc)); var good = StatusCode.IsGood(value.StatusCode);
        runtimeStatus.RecordValue(tagId, good, DateTimeOffset.UtcNow);
        db.Add(new TagReading { OpcTagId = tagId, Value = Convert.ToString(value.Value, System.Globalization.CultureInfo.InvariantCulture) ?? "", StatusCode = value.StatusCode.Code, IsGoodQuality = good, SourceTimestamp = at, ReceivedAt = DateTimeOffset.UtcNow });
        var machine = db.Machines.First(x => x.Id == tag.MachineId); machine.LastCommunicationAt = DateTimeOffset.UtcNow;
        if (!OpcReadingPolicy.CanAffectProduction(good)) { await db.SaveChangesAsync(); logger.LogWarning("Dato OPC descartado por calidad {Status}: {Tag}", value.StatusCode, tag.Name); return; }
        _lastGoodReading[tag.MachineId] = DateTimeOffset.UtcNow;
        if (tag.Purpose == OpcTagPurpose.GoodCounter && TryInt64(value.Value, out var current)) await ProcessCounterAsync(scope.ServiceProvider, tag, current, at);
        else if (tag.Purpose == OpcTagPurpose.MachineRunning && bool.TryParse(Convert.ToString(value.Value), out var running)) await ProcessRunningAsync(scope.ServiceProvider, machine, running);
        else if (tag.Purpose == OpcTagPurpose.Alarm && bool.TryParse(Convert.ToString(value.Value), out var alarm)) await ProcessAlarmAsync(scope.ServiceProvider, machine, alarm);
        else { await db.SaveChangesAsync(); await realtime.SendAsync("MachineUpdated", new { machine.Id, machine.Status, machine.LastCommunicationAt }); }
    }
    private async Task ProcessCounterAsync(IServiceProvider provider, OpcTag tag, long current, DateTimeOffset occurredAt)
    {
        var db = provider.GetRequiredService<IIndustrialData>(); if (!counters.TryGetDelta(tag.Id, current, out var delta)) { await db.SaveChangesAsync(); return; } var assignment = db.MachineAssignments.FirstOrDefault(x => x.MachineId == tag.MachineId && x.IsActive); if (assignment is null) { logger.LogWarning("Incremento OPC ignorado en {Tag}: la máquina no tiene una operación activa asignada.", tag.Name); await db.SaveChangesAsync(); return; }
        var order = db.ProductionOrders.First(x => x.Id == assignment.ProductionOrderId); if (order.Status == OrderStatus.Paused) { logger.LogInformation("Incremento OPC de {Count} pieza(s) ignorado en {Tag}: la orden {Order} está pausada. La línea base del contador fue actualizada.", delta, tag.Name, order.ErpOrderNumber); await db.SaveChangesAsync(); return; } if (order.Status is OrderStatus.Completed or OrderStatus.Closed or OrderStatus.Cancelled) { logger.LogWarning("Incremento OPC ignorado en {Tag}: la orden {Order} ya no admite producción.", tag.Name, order.ErpOrderNumber); await db.SaveChangesAsync(); return; } if (order.TraceabilityMode != TraceabilityMode.Quantity) { logger.LogWarning("Incremento OPC ignorado en {Tag}: la orden {Order} requiere contexto {Mode} que el contador no proporciona.", tag.Name, order.ErpOrderNumber, order.TraceabilityMode); await db.SaveChangesAsync(); return; }
        var piecesToRegister = delta;
        var cyclesPerPiece = 1;
        var piecesPerCycle = 1;
        var pendingCycles = 0;
        if (assignment.ProductionOrderOperationId is Guid operationId)
        {
            var operation = db.ProductionOrderOperations.First(x => x.Id == operationId);
            cyclesPerPiece = operation.RouteStepId is Guid routeStepId
                ? Math.Max(1, db.PartRouteSteps.Where(x => x.Id == routeStepId).Select(x => x.CyclesPerPiece).FirstOrDefault())
                : 1;
            piecesPerCycle = operation.PiecesPerCycle;
            piecesToRegister = operation.RegisterOpcCycles(delta, cyclesPerPiece, piecesPerCycle);
            pendingCycles = operation.PendingOpcCycles;
        }
        if (piecesToRegister == 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Contador OPC {Tag}: {Cycles} ciclo(s) recibidos; {Pending}/{Required} acumulados para completar el siguiente lote de {Multiplier} pieza(s) de {Order}.", tag.Name, delta, pendingCycles, cyclesPerPiece, piecesPerCycle, order.ErpOrderNumber);
            return;
        }
        var production = provider.GetRequiredService<ProductionService>(); for (var piece = 0; piece < piecesToRegister; piece++) await production.RegisterGoodAsync(new QuantityRequest(assignment.ProductionOrderId, tag.MachineId, assignment.OperatorId, 1, occurredAt), default);
        logger.LogInformation("Contador OPC {Tag}: {Cycles} ciclo(s) convertidos en {Pieces} pieza(s) para {Order} con multiplicador x{Multiplier}; remanente {Pending}/{Required}.", tag.Name, delta, piecesToRegister, order.ErpOrderNumber, piecesPerCycle, pendingCycles, cyclesPerPiece);
    }
    private async Task ProcessRunningAsync(IServiceProvider provider, Machine machine, bool running)
    {
        _running[machine.Id] = running; await ApplyMachineStateAsync(provider, machine);
    }
    private async Task ProcessAlarmAsync(IServiceProvider provider, Machine machine, bool alarm)
    {
        var changed = !_alarm.TryGetValue(machine.Id, out var previous) || previous != alarm; _alarm[machine.Id] = alarm; var db = provider.GetRequiredService<IIndustrialData>();
        if (changed && alarm)
        {
            var open = db.DowntimeEvents.FirstOrDefault(x => x.MachineId == machine.Id && x.EndedAt == null); if (open is null) { var assignment = db.MachineAssignments.FirstOrDefault(x => x.MachineId == machine.Id && x.IsActive); await provider.GetRequiredService<ProductionService>().StartDowntimeAsync(new StartDowntimeRequest(machine.Id, assignment?.ProductionOrderId, assignment?.OperatorId, null, "OPC ALARM: paro detectado por Kepware", DateTimeOffset.UtcNow, true), default); }
            var alert = new Alert { MachineId = machine.Id, Code = "MACHINE_ALARM", Message = $"{machine.Name}: paro o alarma activa detectada por OPC UA.", Severity = AlertSeverity.Critical }; db.Add(alert); await db.SaveChangesAsync(); await provider.GetRequiredService<IRealtimeNotifier>().SendAsync("AlertCreated", alert);
        }
        if (changed && !alarm)
        {
            var open = db.DowntimeEvents.FirstOrDefault(x => x.MachineId == machine.Id && x.EndedAt == null && x.IsAutomatic && x.Notes != null && (x.Notes.StartsWith("OPC ALARM:") || x.Notes == "Detectado por OPC UA")); if (open is not null) await provider.GetRequiredService<ProductionService>().EndDowntimeAsync(open.Id, new EndDowntimeRequest(DateTimeOffset.UtcNow), default);
        }
        await ApplyMachineStateAsync(provider, machine);
    }
    private async Task ApplyMachineStateAsync(IServiceProvider provider, Machine machine)
    {
        var db = provider.GetRequiredService<IIndustrialData>(); var realtime = provider.GetRequiredService<IRealtimeNotifier>(); var alarm = _alarm.GetValueOrDefault(machine.Id); var running = _running.GetValueOrDefault(machine.Id); machine.Status = alarm ? MachineStatus.Alarm : running ? MachineStatus.Running : MachineStatus.Idle;
        if (!alarm && running)
        {
            var pendingHelp = db.Alerts.Where(x => x.MachineId == machine.Id && x.Code == "ANDON_HELP" && x.AcknowledgedAt == null).ToList();
            foreach (var alert in pendingHelp) alert.AcknowledgedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync();
        var andonLevel = alarm ? "stop" : running ? "normal" : "idle"; await realtime.SendAsync("MachineUpdated", new { machine.Id, machine.Status, machine.LastCommunicationAt }); await realtime.SendAsync("AndonUpdated", new { MachineId = machine.Id, Level = andonLevel });
    }
    private async Task CheckCommunicationAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<IIndustrialData>(); var realtime = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>(); var now = DateTimeOffset.UtcNow;
        foreach (var machine in db.Machines.Where(x => x.IsActive).ToList()) if (machine.LastCommunicationAt.HasValue && now - machine.LastCommunicationAt > TimeSpan.FromSeconds(machine.CommunicationTimeoutSeconds) && machine.Status != MachineStatus.Offline) { machine.Status = MachineStatus.Offline; var alert = new Alert { MachineId = machine.Id, Code = "OPC_NO_COMM", Message = $"{machine.Name} sin comunicación OPC UA.", Severity = AlertSeverity.Critical }; db.Add(alert); await realtime.SendAsync("AlertCreated", alert, ct); await realtime.SendAsync("MachineUpdated", new { machine.Id, machine.Status }, ct); }
        await db.SaveChangesAsync(ct);
    }
    private static bool TryInt64(object? value, out long result) { try { result = Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture); return true; } catch { result = 0; return false; } }
    private static async Task<ApplicationConfiguration> BuildConfigurationAsync(OpcUaOptions options, bool isProduction, ILogger logger, CancellationToken ct)
    {
        var config = new ApplicationConfiguration { ApplicationName = options.ApplicationName, ApplicationUri = $"urn:{Utils.GetHostName()}:{options.ApplicationName}", ApplicationType = ApplicationType.Client, TransportConfigurations = [], TransportQuotas = new TransportQuotas { OperationTimeout = 15_000 }, ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = checked(options.SessionTimeoutSeconds * 1000) } };
        if (!options.UseSecurity)
        {
            // Do not create, find or validate any certificate in None/None mode.
            config.SecurityConfiguration = new SecurityConfiguration { AutoAcceptUntrustedCertificates = false, RejectSHA1SignedCertificates = true, MinimumCertificateKeySize = 2048 }; return config;
        }
        if (isProduction && options.AutoAcceptUntrustedCertificates) throw new InvalidOperationException("AutoAcceptUntrustedCertificates no puede habilitarse en Production.");
        config.SecurityConfiguration = new SecurityConfiguration
        {
            ApplicationCertificate = new CertificateIdentifier { StoreType = CertificateStoreType.Directory, StorePath = Expand(options.ApplicationCertificateStorePath), SubjectName = options.ApplicationCertificateSubjectName },
            TrustedPeerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = Expand(options.TrustedPeerStorePath) },
            TrustedIssuerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = Expand(options.TrustedIssuerStorePath) },
            RejectedCertificateStore = new CertificateStoreIdentifier { StoreType = CertificateStoreType.Directory, StorePath = Expand(options.RejectedCertificateStorePath) },
            AutoAcceptUntrustedCertificates = options.AutoAcceptUntrustedCertificates,
            RejectSHA1SignedCertificates = true,
            MinimumCertificateKeySize = 2048
        };
        await config.Validate(ApplicationType.Client); var certificate = await config.SecurityConfiguration.ApplicationCertificate.Find(true); if (certificate is null) throw new InvalidOperationException($"UseSecurity=true pero no se encontró un certificado de aplicación con clave privada. Store='{Expand(options.ApplicationCertificateStorePath)}', Subject='{options.ApplicationCertificateSubjectName}'.");
        config.CertificateValidator.CertificateValidation += (_, e) => { if (options.AutoAcceptUntrustedCertificates && !isProduction) { e.Accept = true; logger.LogWarning("Certificado OPC UA no confiable aceptado sólo por configuración de desarrollo: {Subject}", e.Certificate.Subject); } else { e.Accept = false; logger.LogError("Certificado del servidor OPC UA rechazado y almacenado para revisión: {Subject}; {Error}", e.Certificate.Subject, e.Error); } }; return config;
    }
    private static string Expand(string path) => Environment.ExpandEnvironmentVariables(path).Replace('/', Path.DirectorySeparatorChar);
    private static bool IsProduction() => string.Equals(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production", "Production", StringComparison.OrdinalIgnoreCase);
    private static void ValidateOptions(OpcUaOptions options) { if (!Uri.TryCreate(options.EndpointUrl, UriKind.Absolute, out var uri) || uri.Scheme != "opc.tcp") throw new InvalidOperationException("OpcUa:EndpointUrl debe ser una URL opc.tcp válida."); if (options.SessionTimeoutSeconds <= 0) throw new InvalidOperationException("OpcUa:SessionTimeoutSeconds debe ser mayor que cero."); if (options.ReconnectInitialDelaySeconds <= 0 || options.ReconnectMaximumDelaySeconds < options.ReconnectInitialDelaySeconds) throw new InvalidOperationException("Los tiempos de reconexión OPC UA no son válidos."); OpcUaConnectionPolicy.ParseMode(options); OpcUaConnectionPolicy.ResolvePolicyUri(options); if (!options.UseAnonymousLogin && string.IsNullOrWhiteSpace(options.Username)) throw new InvalidOperationException("OpcUa:Username es obligatorio cuando UseAnonymousLogin=false."); }
}
