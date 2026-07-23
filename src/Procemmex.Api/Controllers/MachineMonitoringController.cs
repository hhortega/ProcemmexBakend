using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/machine-monitoring")]
public sealed class MachineMonitoringController(IIndustrialData db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<MachineMonitorDto>> Get(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var machines = await db.Machines.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct);
        var stations = await db.Stations.ToDictionaryAsync(x => x.Id, ct);
        var assignments = await db.MachineAssignments.Where(x => x.IsActive).OrderByDescending(x => x.AssignedAt).ToListAsync(ct);
        var operations = await db.ProductionOrderOperations.Where(x => x.MachineId != null && x.Status != OperationStatus.Completed && x.Status != OperationStatus.Skipped).OrderByDescending(x => x.StartedAt).ToListAsync(ct);
        var operationIds = operations.Select(x => x.Id).ToHashSet();
        var assignmentOperationIds = assignments.Where(x => x.ProductionOrderOperationId.HasValue).Select(x => x.ProductionOrderOperationId!.Value).ToHashSet();
        var missingOperations = await db.ProductionOrderOperations.Where(x => assignmentOperationIds.Contains(x.Id) && !operationIds.Contains(x.Id)).ToListAsync(ct);
        operations.AddRange(missingOperations);
        var orderIds = assignments.Select(x => x.ProductionOrderId).Concat(operations.Select(x => x.ProductionOrderId)).Distinct().ToHashSet();
        var orders = await db.ProductionOrders.Where(x => orderIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var operators = await db.Operators.ToDictionaryAsync(x => x.Id, ct);
        var downtimes = await db.DowntimeEvents.Where(x => x.EndedAt == null).OrderByDescending(x => x.StartedAt).ToListAsync(ct);
        var reasonIds = downtimes.Where(x => x.DowntimeReasonId.HasValue).Select(x => x.DowntimeReasonId!.Value).ToHashSet();
        var reasons = await db.DowntimeReasons.Where(x => reasonIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var tags = await db.OpcTags.Where(x => x.IsEnabled).ToListAsync(ct);
        var tagIds = tags.Select(x => x.Id).ToHashSet();
        var readings = await db.TagReadings.Where(x => tagIds.Contains(x.OpcTagId)).OrderByDescending(x => x.ReceivedAt).ToListAsync(ct);

        return machines.Select(machine =>
        {
            var assignment = assignments.FirstOrDefault(x => x.MachineId == machine.Id);
            var operation = assignment?.ProductionOrderOperationId is Guid operationId ? operations.FirstOrDefault(x => x.Id == operationId) : operations.FirstOrDefault(x => x.MachineId == machine.Id);
            var orderId = operation?.ProductionOrderId ?? assignment?.ProductionOrderId;
            var order = orderId.HasValue && orders.TryGetValue(orderId.Value, out var foundOrder) ? foundOrder : null;
            var downtime = downtimes.FirstOrDefault(x => x.MachineId == machine.Id);
            var machineTags = tags.Where(x => x.MachineId == machine.Id).ToList();
            var latestReading = readings.FirstOrDefault(x => machineTags.Any(t => t.Id == x.OpcTagId));
            var operatorName = assignment?.OperatorId is Guid operatorId && operators.TryGetValue(operatorId, out var foundOperator) ? foundOperator.Name : null;
            var timeout = TimeSpan.FromSeconds(Math.Max(10, machine.CommunicationTimeoutSeconds));
            var opcOnline = latestReading is not null && latestReading.IsGoodQuality && now - latestReading.ReceivedAt <= timeout;
            var reason = downtime?.DowntimeReasonId is Guid reasonId && reasons.TryGetValue(reasonId, out var foundReason) ? foundReason.Name : null;
            return new MachineMonitorDto(machine.Id, machine.Code, machine.Name, machine.Status, machine.LastCommunicationAt, machine.CommunicationTimeoutSeconds, stations.TryGetValue(machine.StationId, out var station) ? station.Name : "Sin estación", machineTags.Count, opcOnline, latestReading?.ReceivedAt, order?.Id, order?.ErpOrderNumber, order?.PartNumber, order?.PartDescription, order?.RequiredQuantity ?? 0, operation?.Id, operation?.OperationCode, operation?.Description, operation?.OperationGoodQuantity ?? 0, operation?.ScrapQuantity ?? 0, operation?.AvailableOutputQuantity ?? 0, operation?.PlannedQuantity ?? 0, operatorName, downtime?.Id, downtime?.StartedAt, reason, downtime?.Notes);
        }).ToList();
    }
}

public sealed record MachineMonitorDto(Guid MachineId, string Code, string Name, MachineStatus Status, DateTimeOffset? LastCommunicationAt, int CommunicationTimeoutSeconds, string StationName, int OpcTagCount, bool OpcOnline, DateTimeOffset? LastOpcReadingAt, Guid? OrderId, string? ErpOrderNumber, string? PartNumber, string? PartDescription, int RequiredQuantity, Guid? OperationId, string? OperationCode, string? OperationDescription, int GoodQuantity, int ScrapQuantity, int AvailableQuantity, int PlannedQuantity, string? OperatorName, Guid? ActiveDowntimeId, DateTimeOffset? DowntimeStartedAt, string? DowntimeReason, string? DowntimeNotes);
