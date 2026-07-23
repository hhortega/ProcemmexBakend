using Procemmex.Domain;

namespace Procemmex.Application;

public sealed class ErpImportService(IEnumerable<IErpOrderImporter> importers, IIndustrialData db, IClock clock)
{
    public async Task<int> ImportAsync(ErpImportRequest request, CancellationToken ct)
    {
        var importer = importers.FirstOrDefault(x => x.Type.Equals(request.ConnectorType, StringComparison.OrdinalIgnoreCase)) ?? throw new DomainException($"Conector ERP no configurado: {request.ConnectorType}.");
        var rows = await importer.ImportAsync(request, ct); var changed = 0;
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.ErpOrderNumber) || row.RequiredQuantity <= 0) continue;
            var entity = db.ProductionOrders.FirstOrDefault(x => x.ErpOrderNumber == row.ErpOrderNumber);
            if (entity is null) { db.Add(new ProductionOrder { ErpOrderNumber = row.ErpOrderNumber, PartNumber = row.PartNumber, PartDescription = row.PartDescription, RequiredQuantity = row.RequiredQuantity, DueDate = row.DueDate }); changed++; }
            else { entity.PartNumber = row.PartNumber; entity.PartDescription = row.PartDescription; entity.RequiredQuantity = row.RequiredQuantity; entity.DueDate = row.DueDate; entity.UpdatedAt = clock.UtcNow; changed++; }
        }
        await db.SaveChangesAsync(ct); return changed;
    }
}

public sealed class ReportingService(IIndustrialData db)
{
    public WipDashboardDto Wip(DashboardFilter f)
    {
        var stations = db.Stations.Where(x => !f.AreaId.HasValue || x.AreaId == f.AreaId).OrderBy(x => x.Name).ToList(); if (f.StationId.HasValue) stations = stations.Where(x => x.Id == f.StationId).ToList(); var stationIds = stations.Select(x => x.Id).ToHashSet();
        var orders = db.ProductionOrders.Where(x => (!f.OrderId.HasValue || x.Id == f.OrderId) && (string.IsNullOrEmpty(f.PartNumber) || x.PartNumber == f.PartNumber) && x.Status != OrderStatus.Cancelled).OrderBy(x => x.ErpOrderNumber).ToList(); var orderIds = orders.Select(x => x.Id).ToHashSet();
        var operations = db.ProductionOrderOperations.Where(x => orderIds.Contains(x.ProductionOrderId) && x.StationId.HasValue && stationIds.Contains(x.StationId.Value) && (!f.MachineId.HasValue || x.MachineId == f.MachineId)).OrderBy(x => x.Sequence).ToList();
        var finalStepIds = db.PartRouteSteps.Where(x => x.IsFinalOperation).Select(x => x.Id).ToHashSet(); var usedStationIds = operations.Select(x => x.StationId!.Value).Distinct().ToHashSet(); stations = stations.Where(x => usedStationIds.Contains(x.Id)).OrderBy(x => operations.Where(o => o.StationId == x.Id).Min(o => o.Sequence)).ToList();
        var rows = orders.Where(x => operations.Any(o => o.ProductionOrderId == x.Id)).Select(order => new WipOrderDto(order.Id, order.ErpOrderNumber, order.PartNumber, order.PartDescription, order.Customer, order.RequiredQuantity, operations.Where(x => x.ProductionOrderId == order.Id).Select(op => new WipCellDto(op.StationId!.Value, op.Id, op.Status.ToString(), op.OperationGoodQuantity, finalStepIds.Contains(op.RouteStepId ?? Guid.Empty) ? 0 : op.AvailableOutputQuantity, op.PlannedQuantity)).ToList())).ToList();
        var stationRows = stations.Select(st => new WipStationDto(st.Id, st.Code, st.Name, rows.SelectMany(x => x.Cells).Where(x => x.StationId == st.Id).Sum(x => x.WipQuantity))).ToList(); return new WipDashboardDto(stationRows, rows, stationRows.Sum(x => x.WipQuantity));
    }

    public DashboardDto Dashboard(DashboardFilter f)
    {
        var stationIds = db.Stations.Where(x => (!f.AreaId.HasValue || x.AreaId == f.AreaId) && (!f.StationId.HasValue || x.Id == f.StationId)).Select(x => x.Id).ToHashSet();
        var machines = db.Machines.Where(x => x.IsActive && stationIds.Contains(x.StationId) && (!f.MachineId.HasValue || x.Id == f.MachineId)).ToList();
        var machineIds = machines.Select(x => x.Id).ToHashSet();
        var ordersQuery = db.ProductionOrders.Where(x => (!f.OrderId.HasValue || x.Id == f.OrderId) && (string.IsNullOrEmpty(f.PartNumber) || x.PartNumber == f.PartNumber));
        if (f.AreaId.HasValue || f.StationId.HasValue || f.MachineId.HasValue) { var scopedOrderIds = db.ProductionOrderOperations.Where(x => x.StationId.HasValue && stationIds.Contains(x.StationId.Value) && (!f.MachineId.HasValue || x.MachineId == f.MachineId)).Select(x => x.ProductionOrderId); ordersQuery = ordersQuery.Where(x => scopedOrderIds.Contains(x.Id)); }
        var orders = ordersQuery.ToList(); var orderIds = orders.Select(x => x.Id).ToHashSet();
        var events = db.ProductionEvents.Where(x => orderIds.Contains(x.ProductionOrderId) && machineIds.Contains(x.MachineId));
        if (f.From.HasValue) events = events.Where(x => x.OccurredAt >= f.From.Value); if (f.To.HasValue) events = events.Where(x => x.OccurredAt < f.To.Value);
        if (f.ShiftId.HasValue) events = events.Where(x => x.ShiftId == f.ShiftId); else if (f.OutsideShift) events = events.Where(x => x.ShiftId == null);
        var rows = events.ToList(); var hasPeriodFilter = f.From.HasValue || f.To.HasValue || f.ShiftId.HasValue || f.OutsideShift || f.AreaId.HasValue || f.StationId.HasValue || f.MachineId.HasValue;
        var producedTrace = db.TraceabilityEvents.Where(x => orderIds.Contains(x.ProductionOrderId) && x.EventType == TraceabilityEventType.QuantityProduced && x.MachineId.HasValue && machineIds.Contains(x.MachineId.Value));
        if (f.From.HasValue) producedTrace = producedTrace.Where(x => x.OccurredAt >= f.From.Value); if (f.To.HasValue) producedTrace = producedTrace.Where(x => x.OccurredAt < f.To.Value);
        if (f.ShiftId.HasValue) producedTrace = producedTrace.Where(x => x.ShiftId == f.ShiftId); else if (f.OutsideShift) producedTrace = producedTrace.Where(x => x.ShiftId == null);
        var producedRows = producedTrace.ToList();
        var operationProduction = producedRows.Sum(x => x.Quantity); var finalStepIdsForKpi = db.PartRouteSteps.Where(x => x.IsFinalOperation).Select(x => x.Id).ToHashSet(); var operationRouteSteps = db.ProductionOrderOperations.Where(x => orderIds.Contains(x.ProductionOrderId)).Select(x => new { x.Id, x.RouteStepId }).ToList().ToDictionary(x => x.Id, x => x.RouteStepId);
        var finalGood = hasPeriodFilter ? producedRows.Where(x => operationRouteSteps.TryGetValue(x.ProductionOrderOperationId, out var routeStepId) && routeStepId.HasValue && finalStepIdsForKpi.Contains(routeStepId.Value)).Sum(x => x.Quantity) : orders.Sum(x => x.FinalGoodQuantity);
        var scrap = hasPeriodFilter ? rows.Where(x => x.Type == ProductionEventType.Scrap).Sum(x => x.Quantity) : orders.Sum(x => x.ScrapQuantity);
        var rework = hasPeriodFilter ? rows.Where(x => x.Type == ProductionEventType.Rework).Sum(x => x.Quantity) : orders.Sum(x => x.ReworkQuantity);
        var pending = orders.Where(x => x.Status != OrderStatus.Completed && x.Status != OrderStatus.Closed && x.Status != OrderStatus.Cancelled).Sum(x => Math.Max(0, x.RequiredQuantity - x.FinalGoodQuantity));
        var required = orders.Sum(x => x.RequiredQuantity); var cumulativeFinalGood = orders.Sum(x => x.FinalGoodQuantity); var now = DateTimeOffset.UtcNow;
        var downtimeQuery = db.DowntimeEvents.Where(x => machineIds.Contains(x.MachineId) && (!f.OrderId.HasValue || x.ProductionOrderId == f.OrderId) && (!f.From.HasValue || x.EndedAt == null || x.EndedAt >= f.From) && (!f.To.HasValue || x.StartedAt < f.To));
        if (f.ShiftId.HasValue) downtimeQuery = downtimeQuery.Where(x => x.ShiftId == f.ShiftId); else if (f.OutsideShift) downtimeQuery = downtimeQuery.Where(x => x.ShiftId == null);
        var downtime = downtimeQuery.ToList();
        var downMinutes = downtime.Sum(x => Math.Max(0, ((x.EndedAt ?? f.To ?? now) - (f.From.HasValue && x.StartedAt < f.From ? f.From.Value : x.StartedAt)).TotalMinutes));
        var trace = db.TraceabilityEvents.Where(x => orderIds.Contains(x.ProductionOrderId)); if (f.From.HasValue) trace = trace.Where(x => x.OccurredAt >= f.From); if (f.To.HasValue) trace = trace.Where(x => x.OccurredAt < f.To); var traceRows = trace.ToList();
        var held = Math.Max(0, traceRows.Where(x => x.EventType == TraceabilityEventType.Hold).Sum(x => x.Quantity) - traceRows.Where(x => x.EventType == TraceabilityEventType.Release).Sum(x => x.Quantity));
        var unavailable = machines.Count(x => x.Status is MachineStatus.Offline or MachineStatus.Unknown); var totalProduction = operationProduction + scrap; var quality = totalProduction == 0 ? 0 : Math.Round(100m * operationProduction / totalProduction, 2);
        var grossMinutes = f.From.HasValue && f.To.HasValue && f.To > f.From ? (decimal)(f.To.Value - f.From.Value).TotalMinutes * machines.Count : 0m; var reasonPlanned = db.DowntimeReasons.ToDictionary(x => x.Id, x => x.IsPlanned);
        decimal DowntimeDuration(DowntimeEvent item) => Math.Max(0, (decimal)((item.EndedAt ?? f.To ?? now) - (f.From.HasValue && item.StartedAt < f.From ? f.From.Value : item.StartedAt)).TotalMinutes);
        var plannedStops = downtime.Where(x => x.DowntimeReasonId.HasValue && reasonPlanned.GetValueOrDefault(x.DowntimeReasonId.Value)).Sum(DowntimeDuration); var unplannedStops = downtime.Where(x => !x.DowntimeReasonId.HasValue || !reasonPlanned.GetValueOrDefault(x.DowntimeReasonId.Value)).Sum(DowntimeDuration); var plannedMinutes = Math.Max(0, grossMinutes - plannedStops); var uptimeMinutes = Math.Max(0, plannedMinutes - unplannedStops);
        var availability = plannedMinutes > 0 ? Math.Round(100m * uptimeMinutes / plannedMinutes, 2) : machines.Count == 0 ? 0 : Math.Round(100m * (machines.Count - unavailable) / machines.Count, 2);
        var cycleSecondsByOperation = db.ProductionOrderOperations.Where(x => orderIds.Contains(x.ProductionOrderId) && x.RouteStepId.HasValue).Join(db.PartRouteSteps, x => x.RouteStepId, x => (Guid?)x.Id, (operation, step) => new { operation.Id, step.StandardCycleTimeSeconds }).ToList().ToDictionary(x => x.Id, x => x.StandardCycleTimeSeconds);
        var idealSeconds = producedRows.Sum(x => (decimal)x.Quantity * cycleSecondsByOperation.GetValueOrDefault(x.ProductionOrderOperationId)); var performance = uptimeMinutes > 0 ? Math.Min(100m, Math.Round(100m * idealSeconds / (uptimeMinutes * 60m), 2)) : 0m; var oee = Math.Round(availability * performance * quality / 10000m, 2); var takt = required > 0 && plannedMinutes > 0 ? Math.Round(plannedMinutes * 60m / required, 2) : 0m;
        var shifts = db.Shifts.ToDictionary(x => x.Id, x => x.Name); var machineNames = machines.ToDictionary(x => x.Id, x => x.Name); var reasonNames = db.DowntimeReasons.ToDictionary(x => x.Id, x => x.Name); var scrapTypeNames = db.ScrapTypes.ToDictionary(x => x.Id, x => x.Name);
        var scrapEventsQuery = db.ScrapEvents.Where(x => orderIds.Contains(x.ProductionOrderId) && machineIds.Contains(x.MachineId)); if (f.From.HasValue) scrapEventsQuery = scrapEventsQuery.Where(x => x.OccurredAt >= f.From); if (f.To.HasValue) scrapEventsQuery = scrapEventsQuery.Where(x => x.OccurredAt < f.To); if (f.ShiftId.HasValue) scrapEventsQuery = scrapEventsQuery.Where(x => x.ShiftId == f.ShiftId); else if (f.OutsideShift) scrapEventsQuery = scrapEventsQuery.Where(x => x.ShiftId == null); var scrapRows = scrapEventsQuery.ToList();
        var reworkEventsQuery = db.ReworkEvents.Where(x => orderIds.Contains(x.ProductionOrderId) && machineIds.Contains(x.MachineId)); if (f.From.HasValue) reworkEventsQuery = reworkEventsQuery.Where(x => x.OccurredAt >= f.From); if (f.To.HasValue) reworkEventsQuery = reworkEventsQuery.Where(x => x.OccurredAt < f.To); if (f.ShiftId.HasValue) reworkEventsQuery = reworkEventsQuery.Where(x => x.ShiftId == f.ShiftId); else if (f.OutsideShift) reworkEventsQuery = reworkEventsQuery.Where(x => x.ShiftId == null); var reworkRows = reworkEventsQuery.ToList();
        var charts = new DashboardChartsDto(
            producedRows.GroupBy(x => PlantTime(x.OccurredAt).Hour).OrderBy(x => x.Key).Select(x => new HourlyProductionPoint($"{x.Key:00}:00", x.Sum(y => y.Quantity))).ToList(),
            producedRows.Select(x => x.ShiftId).Concat(rows.Where(x => x.Type == ProductionEventType.Scrap).Select(x => x.ShiftId)).Distinct().Select(shiftId => new ShiftProductionPoint(shiftId.HasValue && shifts.TryGetValue(shiftId.Value, out var shiftName) ? shiftName : "Fuera de turno", producedRows.Where(x => x.ShiftId == shiftId).Sum(x => x.Quantity), rows.Where(x => x.ShiftId == shiftId && x.Type == ProductionEventType.Scrap).Sum(x => x.Quantity))).OrderBy(x => x.Shift).ToList(),
            scrapRows.GroupBy(x => x.ScrapTypeId).Select(x => new ScrapTypePoint(scrapTypeNames.TryGetValue(x.Key, out var typeName) ? typeName : "Sin clasificar", x.Sum(y => y.Quantity))).OrderByDescending(x => x.Quantity).ToList(),
            scrapRows.GroupBy(x => x.MachineId).Select(x => new MachineQuantityPoint(machineNames.TryGetValue(x.Key, out var machineName) ? machineName : "Máquina desconocida", x.Sum(y => y.Quantity))).OrderByDescending(x => x.Quantity).ToList(),
            downtime.GroupBy(x => x.DowntimeReasonId).Select(x => new DowntimeReasonPoint(x.Key.HasValue && reasonNames.TryGetValue(x.Key.Value, out var reasonName) ? reasonName : "Sin clasificar", Math.Round((decimal)x.Sum(y => Math.Max(0, ((y.EndedAt ?? f.To ?? now) - (f.From.HasValue && y.StartedAt < f.From ? f.From.Value : y.StartedAt)).TotalMinutes)), 2))).OrderByDescending(x => x.Minutes).ToList(),
            downtime.GroupBy(x => x.MachineId).Select(x => new MachineMinutesPoint(machineNames.TryGetValue(x.Key, out var machineName) ? machineName : "Máquina desconocida", Math.Round((decimal)x.Sum(y => Math.Max(0, ((y.EndedAt ?? f.To ?? now) - (f.From.HasValue && y.StartedAt < f.From ? f.From.Value : y.StartedAt)).TotalMinutes)), 2))).OrderByDescending(x => x.Minutes).ToList(),
            orders.Select(x => new OrderProgressPoint(x.Id, x.RequiredQuantity == 0 ? 0 : Math.Round(100m * x.FinalGoodQuantity / x.RequiredQuantity, 2), x.PartNumber, x.FinalGoodQuantity, x.RequiredQuantity)).OrderByDescending(x => x.Progress).ToList(),
            new List<ReworkOutcomePoint> { new("Recuperadas", reworkRows.Sum(x => x.RecoveredQuantity)), new("Scrap", reworkRows.Sum(x => x.ScrapQuantity)), new("Pendientes", reworkRows.Sum(x => Math.Max(0, x.Quantity - x.RecoveredQuantity - x.ScrapQuantity))) });
        return new DashboardDto(machines.Count(x => x.Status == MachineStatus.Running), machines.Count(x => x.Status == MachineStatus.Stopped), unavailable, orders.Count(x => x.Status is OrderStatus.Assigned or OrderStatus.Running or OrderStatus.Paused), orders.Count(x => x.DueDate < now && x.Status is not OrderStatus.Completed and not OrderStatus.Closed and not OrderStatus.Cancelled), orders.Count(x => x.Status is OrderStatus.Completed or OrderStatus.Closed), finalGood, operationProduction, totalProduction, pending, scrap, totalProduction == 0 ? 0 : Math.Round(100m * scrap / totalProduction, 2), quality, rework, held, downtime.Count(x => x.EndedAt == null), Math.Round((decimal)downMinutes, 2), Math.Round(plannedMinutes, 2), Math.Round(uptimeMinutes, 2), Math.Round(unplannedStops, 2), availability, performance, quality, oee, takt, required == 0 ? 0 : Math.Round(100m * cumulativeFinalGood / required, 2), machines.Select(x => (object)new { x.Id, x.Code, x.Name, x.Status, x.LastCommunicationAt }).ToList(), charts);
    }
    private static DateTimeOffset PlantTime(DateTimeOffset value) { try { return TimeZoneInfo.ConvertTime(value, TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time (Mexico)")); } catch (TimeZoneNotFoundException) { try { return TimeZoneInfo.ConvertTime(value, TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City")); } catch (TimeZoneNotFoundException) { return value; } } }
    public object Report(ReportFilter f)
    {
        var events = db.ProductionEvents.Where(x => x.OccurredAt >= f.From && x.OccurredAt < f.To);
        if (f.ShiftId.HasValue) events = events.Where(x => x.ShiftId == f.ShiftId); if (f.MachineId.HasValue) events = events.Where(x => x.MachineId == f.MachineId); if (f.OrderId.HasValue) events = events.Where(x => x.ProductionOrderId == f.OrderId); if (f.OperatorId.HasValue) events = events.Where(x => x.OperatorId == f.OperatorId);
        if (f.AreaId.HasValue) { var stationIds = db.Stations.Where(x => x.AreaId == f.AreaId).Select(x => x.Id); var machineIds = db.Machines.Where(x => stationIds.Contains(x.StationId)).Select(x => x.Id); events = events.Where(x => machineIds.Contains(x.MachineId)); }
        var rows = events.ToList(); var good = rows.Where(x => x.Type == ProductionEventType.GoodPiece).Sum(x => x.Quantity); var scrap = rows.Where(x => x.Type == ProductionEventType.Scrap).Sum(x => x.Quantity); var rework = rows.Where(x => x.Type == ProductionEventType.Rework).Sum(x => x.Quantity);
        var downtime = db.DowntimeEvents.Where(x => x.StartedAt < f.To && (x.EndedAt == null || x.EndedAt >= f.From));
        if (f.ShiftId.HasValue) downtime = downtime.Where(x => x.ShiftId == f.ShiftId);
        if (f.MachineId.HasValue) downtime = downtime.Where(x => x.MachineId == f.MachineId);
        if (f.OrderId.HasValue) downtime = downtime.Where(x => x.ProductionOrderId == f.OrderId);
        if (f.OperatorId.HasValue) downtime = downtime.Where(x => x.OperatorId == f.OperatorId);
        if (f.AreaId.HasValue)
        {
            var stationIds = db.Stations.Where(x => x.AreaId == f.AreaId).Select(x => x.Id);
            var machineIds = db.Machines.Where(x => stationIds.Contains(x.StationId)).Select(x => x.Id);
            downtime = downtime.Where(x => machineIds.Contains(x.MachineId));
        }
        var downtimeMinutes = downtime.ToList().Sum(x => Math.Max(0, ((x.EndedAt ?? f.To) - (x.StartedAt < f.From ? f.From : x.StartedAt)).TotalMinutes));
        var availableMinutes = Math.Max(0, (f.To - f.From).TotalMinutes); var efficiency = availableMinutes == 0 ? 0 : Math.Max(0, Math.Round(100m * (decimal)(availableMinutes - downtimeMinutes) / (decimal)availableMinutes, 2));
        var byShift = rows.GroupBy(x => x.ShiftId).Select(g => new { ShiftId = g.Key, Good = g.Where(x => x.Type == ProductionEventType.GoodPiece).Sum(x => x.Quantity), Scrap = g.Where(x => x.Type == ProductionEventType.Scrap).Sum(x => x.Quantity), Rework = g.Where(x => x.Type == ProductionEventType.Rework).Sum(x => x.Quantity) }).ToList();
        return new { f.From, f.To, GoodQuantity = good, ScrapQuantity = scrap, ReworkQuantity = rework, TotalProducedQuantity = good + scrap + rework, ScrapRate = good + scrap == 0 ? 0 : Math.Round(100m * scrap / (good + scrap), 2), DowntimeMinutes = Math.Round(downtimeMinutes, 2), MachineEfficiencyPercent = efficiency, ProductionByShift = byShift, Events = rows };
    }
}
