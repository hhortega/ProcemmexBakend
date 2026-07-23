using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController]
[Route("api/andon")]
public sealed class AndonController(IIndustrialData db, ProductionService production, IRealtimeNotifier realtime) : ControllerBase
{
    [HttpGet("{machineId:guid}")]
    public async Task<ActionResult<AndonStatusDto>> Status(Guid machineId, CancellationToken ct)
    {
        if (!await db.Machines.AnyAsync(x => x.Id == machineId, ct)) return NotFound();
        return Ok(await Current(machineId, ct));
    }

    [HttpPost]
    public async Task<ActionResult<AndonStatusDto>> Set(AndonRequest request, CancellationToken ct)
    {
        if (!await db.Machines.AnyAsync(x => x.Id == request.MachineId, ct)) return NotFound("Máquina no encontrada.");
        var level = request.Level.Trim().ToLowerInvariant();
        if (level == "normal")
        {
            var alerts = await db.Alerts.Where(x => x.MachineId == request.MachineId && x.Code == "ANDON_HELP" && x.AcknowledgedAt == null).ToListAsync(ct);
            foreach (var alert in alerts) alert.AcknowledgedAt = DateTimeOffset.UtcNow;
            var stops = await db.DowntimeEvents.Where(x => x.MachineId == request.MachineId && x.EndedAt == null && x.Notes != null && x.Notes.StartsWith("ANDON:")).ToListAsync(ct);
            foreach (var stop in stops) await production.EndDowntimeAsync(stop.Id, new EndDowntimeRequest(DateTimeOffset.UtcNow), ct);
            await db.SaveChangesAsync(ct);
        }
        else if (level == "help")
        {
            if (!await db.Alerts.AnyAsync(x => x.MachineId == request.MachineId && x.Code == "ANDON_HELP" && x.AcknowledgedAt == null, ct))
            {
                var alert = new Alert { MachineId = request.MachineId, Code = "ANDON_HELP", Message = string.IsNullOrWhiteSpace(request.Notes) ? "El operador solicita ayuda en la estación." : request.Notes.Trim(), Severity = AlertSeverity.Warning };
                db.Add(alert); await db.SaveChangesAsync(ct); await realtime.SendAsync("AlertCreated", alert, ct);
            }
        }
        else if (level == "stop")
        {
            if (!request.DowntimeReasonId.HasValue) return BadRequest("Debe seleccionar un motivo de paro.");
            if (!await db.DowntimeReasons.AnyAsync(x => x.Id == request.DowntimeReasonId && x.IsActive, ct)) return BadRequest("El motivo de paro no existe o está inactivo.");
            var open = await db.DowntimeEvents.FirstOrDefaultAsync(x => x.MachineId == request.MachineId && x.EndedAt == null, ct);
            if (open is null)
            {
                await production.StartDowntimeAsync(new StartDowntimeRequest(request.MachineId, request.ProductionOrderId, request.OperatorId, request.DowntimeReasonId, $"ANDON: {request.Notes?.Trim() ?? "Paro solicitado por operador"}", DateTimeOffset.UtcNow, false), ct);
            }
            else
            {
                open.DowntimeReasonId = request.DowntimeReasonId;
                open.ProductionOrderId ??= request.ProductionOrderId;
                open.OperatorId ??= request.OperatorId;
                if (!string.IsNullOrWhiteSpace(request.Notes))
                {
                    var operatorNote = $"ANDON: {request.Notes.Trim()}";
                    if (string.IsNullOrWhiteSpace(open.Notes)) open.Notes = operatorNote;
                    else if (!open.Notes.Contains(operatorNote, StringComparison.Ordinal)) open.Notes = $"{open.Notes} | {operatorNote}";
                }
                await db.SaveChangesAsync(ct);
            }
        }
        else return BadRequest("Nivel Andon no válido.");

        var status = await Current(request.MachineId, ct); await realtime.SendAsync("AndonUpdated", status, ct); return Ok(status);
    }

    private async Task<AndonStatusDto> Current(Guid machineId, CancellationToken ct)
    {
        var machine = await db.Machines.FirstAsync(x => x.Id == machineId, ct);
        var stop = await db.DowntimeEvents.Where(x => x.MachineId == machineId && x.EndedAt == null).OrderByDescending(x => x.StartedAt).FirstOrDefaultAsync(ct);
        var help = await db.Alerts.Where(x => x.MachineId == machineId && x.Code == "ANDON_HELP" && x.AcknowledgedAt == null).OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        var isIdle = machine.Status is MachineStatus.Idle or MachineStatus.Unknown; var level = stop is not null || machine.Status is MachineStatus.Alarm or MachineStatus.Stopped ? "stop" : help is not null || isIdle ? "help" : machine.Status == MachineStatus.Running ? "normal" : machine.Status == MachineStatus.Offline ? "offline" : "help";
        return new AndonStatusDto(machineId, level, stop?.StartedAt ?? help?.CreatedAt, stop?.DowntimeReasonId, stop?.Notes ?? help?.Message ?? (isIdle ? "Máquina encendida sin trabajar." : machine.Status == MachineStatus.Offline ? "Sin comunicación OPC UA." : null));
    }
}

public sealed record AndonRequest(Guid MachineId, Guid? ProductionOrderId, Guid? OperatorId, string Level, Guid? DowntimeReasonId, string? Notes);
public sealed record AndonStatusDto(Guid MachineId, string Level, DateTimeOffset? ActivatedAt, Guid? DowntimeReasonId, string? Notes);
