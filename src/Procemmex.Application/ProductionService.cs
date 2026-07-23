using Procemmex.Domain;

namespace Procemmex.Application;

public sealed class ProductionService(IIndustrialData db, IShiftResolver shifts, IRealtimeNotifier realtime, IClock clock, RouteProductionService routes)
{
    public async Task<MachineAssignment> AssignAsync(Guid orderId, AssignOrderRequest request, CancellationToken ct)
    {
        var order = Require(db.ProductionOrders, orderId, "Orden"); Require(db.Machines, request.MachineId, "Máquina");
        foreach (var current in db.MachineAssignments.Where(x => x.MachineId == request.MachineId && x.IsActive)) current.IsActive = false;
        var assignment = new MachineAssignment { ProductionOrderId = orderId, MachineId = request.MachineId, OperatorId = request.OperatorId, IsActive = true, AssignedAt = clock.UtcNow };
        db.Add(assignment); order.Status = OrderStatus.Assigned; order.UpdatedAt = clock.UtcNow; await db.SaveChangesAsync(ct); await realtime.SendAsync("OrderUpdated", ToItem(order), ct); return assignment;
    }
    public Task StartAsync(Guid id, CancellationToken ct) => ChangeStatus(id, OrderStatus.Running, ProductionEventType.OrderStarted, "OrderUpdated", ct);
    public Task PauseAsync(Guid id, CancellationToken ct) => ChangeStatus(id, OrderStatus.Paused, ProductionEventType.OrderPaused, "OrderUpdated", ct);
    public Task CloseAsync(Guid id, CancellationToken ct) => ChangeStatus(id, OrderStatus.Closed, ProductionEventType.OrderClosed, "OrderUpdated", ct);
    public async Task RegisterGoodAsync(QuantityRequest request, CancellationToken ct)
    {
        var at = request.OccurredAt ?? clock.UtcNow; var order = Require(db.ProductionOrders, request.ProductionOrderId, "Orden"); if (order.Status == OrderStatus.Paused) throw new DomainException("La orden está pausada; no se permite registrar producción buena."); if (order.Status is OrderStatus.Completed or OrderStatus.Closed or OrderStatus.Cancelled) throw new DomainException("La orden ya no admite producción buena."); ValidateQuantity(request.Quantity); var shift = await shifts.ResolveAsync(at, ct); var assignment = db.MachineAssignments.FirstOrDefault(x => x.ProductionOrderId == order.Id && x.MachineId == request.MachineId && x.IsActive);
        if (assignment?.ProductionOrderOperationId is Guid operationId) { await routes.ProduceGoodAsync(operationId, new ProduceOperationRequest(request.Quantity, request.OperatorId, null, null, at), ct); return; } else { order.AddGood(request.Quantity); order.EvaluateCompletion(true); }
        db.Add(new GoodPiece { ProductionOrderId = order.Id, MachineId = request.MachineId, OperatorId = request.OperatorId, ShiftId = shift?.Id, Quantity = request.Quantity, OccurredAt = at });
        AddEvent(order.Id, request.MachineId, request.OperatorId, shift?.Id, ProductionEventType.GoodPiece, request.Quantity, at); await db.SaveChangesAsync(ct); await realtime.SendAsync("PieceProduced", request, ct); await realtime.SendAsync("OrderUpdated", ToItem(order), ct);
    }
    public async Task RegisterScrapAsync(ScrapRequest request, CancellationToken ct)
    {
        var at = request.OccurredAt ?? clock.UtcNow; var order = Require(db.ProductionOrders, request.ProductionOrderId, "Orden"); Require(db.ScrapTypes, request.ScrapTypeId, "Tipo de scrap"); ValidateQuantity(request.Quantity); var shift = await shifts.ResolveAsync(at, ct);
        if (request.ProductionOrderOperationId is Guid operationId)
        {
            var operation = Require(db.ProductionOrderOperations, operationId, "Operación");
            if (operation.ProductionOrderId != order.Id || operation.MachineId != request.MachineId) throw new DomainException("La operación de scrap no corresponde a la orden y máquina seleccionadas.");
            operation.DeclareScrap(request.Quantity);
            var routeOperations = db.ProductionOrderOperations.Where(x => x.ProductionOrderId == order.Id).OrderBy(x => x.Sequence).ToList();
            var upstream = routeOperations.Where(x => x.Sequence < operation.Sequence && x.Status != OperationStatus.Skipped).ToList();
            foreach (var upstreamOperation in upstream) upstreamOperation.AddReplacementRequirement(request.Quantity);
            var firstOperation = upstream.FirstOrDefault() ?? (routeOperations.FirstOrDefault()?.Id == operation.Id ? operation : null);
            firstOperation?.Receive(request.Quantity);
            if (order.Status == OrderStatus.Completed) order.Status = OrderStatus.Running;
            foreach (var affected in upstream.Append(operation)) await realtime.SendAsync("OperationUpdated", affected, ct);
        }
        order.AddScrap(request.Quantity); db.Add(new ScrapEvent { ProductionOrderId = order.Id, ProductionOrderOperationId = request.ProductionOrderOperationId, MachineId = request.MachineId, ScrapTypeId = request.ScrapTypeId, OperatorId = request.OperatorId, ShiftId = shift?.Id, Quantity = request.Quantity, Notes = request.Notes, OccurredAt = at });
        AddEvent(order.Id, request.MachineId, request.OperatorId, shift?.Id, ProductionEventType.Scrap, request.Quantity, at); await db.SaveChangesAsync(ct); await realtime.SendAsync("ScrapRegistered", request, ct); await realtime.SendAsync("OrderUpdated", ToItem(order), ct);
    }
    public async Task ReconcileScrapReplacementsAsync(CancellationToken ct)
    {
        var orders = db.ProductionOrders.Where(x => x.Status != OrderStatus.Closed && x.Status != OrderStatus.Cancelled).ToList();
        foreach (var order in orders)
        {
            order.ReconcilePhysicalTotal();
            var operations = db.ProductionOrderOperations.Where(x => x.ProductionOrderId == order.Id && x.Status != OperationStatus.Skipped).OrderBy(x => x.Sequence).ToList();
            if (operations.Count == 0) continue;
            var operationIds = operations.Select(x => x.Id).ToHashSet();
            var scrapByOperation = db.ScrapEvents.Where(x => x.ProductionOrderId == order.Id && x.ProductionOrderOperationId.HasValue && operationIds.Contains(x.ProductionOrderOperationId.Value)).GroupBy(x => x.ProductionOrderOperationId!.Value).ToDictionary(x => x.Key, x => x.Sum(y => y.Quantity));
            var totalScrap = scrapByOperation.Values.Sum();
            foreach (var operation in operations)
            {
                var downstreamScrap = operations.Where(x => x.Sequence > operation.Sequence).Sum(x => scrapByOperation.GetValueOrDefault(x.Id));
                operation.EnsurePlannedQuantity(order.RequiredQuantity + downstreamScrap);
            }
            operations[0].EnsureInputQuantity(order.RequiredQuantity + totalScrap);
        }
        await db.SaveChangesAsync(ct);
    }
    public async Task RegisterReworkAsync(ReworkRequest request, CancellationToken ct)
    {
        var at = request.OccurredAt ?? clock.UtcNow; var order = Require(db.ProductionOrders, request.ProductionOrderId, "Orden"); ValidateQuantity(request.Quantity); var shift = await shifts.ResolveAsync(at, ct);
        order.AddRework(request.Quantity); db.Add(new ReworkEvent { ProductionOrderId = order.Id, MachineId = request.MachineId, OperatorId = request.OperatorId, ShiftId = shift?.Id, Quantity = request.Quantity, Reason = request.Reason, OccurredAt = at });
        AddEvent(order.Id, request.MachineId, request.OperatorId, shift?.Id, ProductionEventType.Rework, request.Quantity, at); await db.SaveChangesAsync(ct); await realtime.SendAsync("ReworkRegistered", request, ct); await realtime.SendAsync("OrderUpdated", ToItem(order), ct);
    }
    public async Task<DowntimeEvent> StartDowntimeAsync(StartDowntimeRequest request, CancellationToken ct)
    {
        if (db.DowntimeEvents.Any(x => x.MachineId == request.MachineId && x.EndedAt == null)) throw new DomainException("La máquina ya tiene un paro abierto.");
        var at = request.StartedAt ?? clock.UtcNow; var shift = await shifts.ResolveAsync(at, ct); var item = new DowntimeEvent { MachineId = request.MachineId, ProductionOrderId = request.ProductionOrderId, OperatorId = request.OperatorId, DowntimeReasonId = request.DowntimeReasonId, ShiftId = shift?.Id, StartedAt = at, Notes = request.Notes, IsAutomatic = request.IsAutomatic };
        db.Add(item); if (request.ProductionOrderId is Guid orderId) AddEvent(orderId, request.MachineId, request.OperatorId, shift?.Id, ProductionEventType.DowntimeStarted, 0, at); var machine = Require(db.Machines, request.MachineId, "Máquina"); machine.Status = MachineStatus.Stopped; await db.SaveChangesAsync(ct); await realtime.SendAsync("DowntimeStarted", item, ct); return item;
    }
    public async Task EndDowntimeAsync(Guid id, EndDowntimeRequest request, CancellationToken ct)
    {
        var item = Require(db.DowntimeEvents, id, "Paro"); if (item.EndedAt != null) throw new DomainException("El paro ya fue cerrado."); item.EndedAt = request.EndedAt ?? clock.UtcNow; if (item.EndedAt < item.StartedAt) throw new DomainException("La fecha final no puede ser anterior a la inicial.");
        if (item.ProductionOrderId is Guid orderId) AddEvent(orderId, item.MachineId, item.OperatorId, item.ShiftId, ProductionEventType.DowntimeEnded, 0, item.EndedAt.Value); var machine = Require(db.Machines, item.MachineId, "Máquina"); machine.Status = MachineStatus.Idle; await db.SaveChangesAsync(ct); await realtime.SendAsync("DowntimeEnded", item, ct);
    }
    private async Task ChangeStatus(Guid id, OrderStatus status, ProductionEventType eventType, string signal, CancellationToken ct) { var order = Require(db.ProductionOrders, id, "Orden"); var assignment = db.MachineAssignments.FirstOrDefault(x => x.ProductionOrderId == id && x.IsActive) ?? throw new DomainException("La orden no tiene una máquina asignada."); if (status == OrderStatus.Closed && order.Status != OrderStatus.Completed) throw new DomainException("La orden sólo puede cerrarse después de completar la cantidad final y la ruta obligatoria."); order.Status = status; order.UpdatedAt = clock.UtcNow; if (status == OrderStatus.Running) assignment.StartedAt ??= clock.UtcNow; if (status == OrderStatus.Closed) { assignment.EndedAt = clock.UtcNow; assignment.IsActive = false; } AddEvent(id, assignment.MachineId, assignment.OperatorId, null, eventType, 0, clock.UtcNow); await db.SaveChangesAsync(ct); await realtime.SendAsync(signal, ToItem(order), ct); }
    private void AddEvent(Guid order, Guid machine, Guid? op, Guid? shift, ProductionEventType type, int qty, DateTimeOffset at) => db.Add(new ProductionEvent { ProductionOrderId = order, MachineId = machine, OperatorId = op, ShiftId = shift, ShiftClassification = shift.HasValue ? ShiftClassification.Regular : ShiftClassification.OutsideShift, Type = type, Quantity = qty, OccurredAt = at, Source = "API" });
    private static T Require<T>(IQueryable<T> query, Guid id, string name) where T : Entity => query.FirstOrDefault(x => x.Id == id) ?? throw new KeyNotFoundException($"{name} no encontrado(a).");
    private static void ValidateQuantity(int q) { if (q <= 0) throw new DomainException("La cantidad debe ser mayor que cero."); }
    public static ProductionOrderListItem ToItem(ProductionOrder x) => new(x.Id, x.ErpOrderNumber, x.PartNumber, x.PartDescription, x.Customer, x.Priority, x.RequiredQuantity, x.FinalGoodQuantity, x.ScrapQuantity, x.ReworkQuantity, x.FinalGoodQuantity + x.ScrapQuantity, x.Status, x.RequiredQuantity == 0 ? 0 : Math.Round(100m * x.FinalGoodQuantity / x.RequiredQuantity, 2), x.DueDate, x.TraceabilityMode);
}
