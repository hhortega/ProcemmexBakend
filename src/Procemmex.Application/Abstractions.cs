using Procemmex.Domain;

namespace Procemmex.Application;

public interface IIndustrialData
{
    IQueryable<User> Users { get; } IQueryable<Role> Roles { get; } IQueryable<AlertRule> AlertRules { get; }
    IQueryable<Area> Areas { get; } IQueryable<Station> Stations { get; } IQueryable<Machine> Machines { get; } IQueryable<Shift> Shifts { get; } IQueryable<Operator> Operators { get; } IQueryable<ErpIntegrationSetting> ErpIntegrationSettings { get; } IQueryable<Product> Products { get; }
    IQueryable<PartRoute> PartRoutes { get; } IQueryable<PartRouteStep> PartRouteSteps { get; } IQueryable<RouteStepTransition> RouteStepTransitions { get; } IQueryable<ProductionOrder> ProductionOrders { get; } IQueryable<ProductionOrderOperation> ProductionOrderOperations { get; } IQueryable<MachineAssignment> MachineAssignments { get; } IQueryable<OperationTransfer> OperationTransfers { get; } IQueryable<StationSkipReason> StationSkipReasons { get; } IQueryable<StationSkipEvent> StationSkipEvents { get; } IQueryable<ProductionLot> ProductionLots { get; } IQueryable<PieceUnit> PieceUnits { get; } IQueryable<TraceabilityEvent> TraceabilityEvents { get; } IQueryable<ScrapType> ScrapTypes { get; }
    IQueryable<DowntimeReason> DowntimeReasons { get; } IQueryable<DowntimeEvent> DowntimeEvents { get; } IQueryable<OpcServer> OpcServers { get; } IQueryable<OpcTag> OpcTags { get; }
    IQueryable<ProductionEvent> ProductionEvents { get; } IQueryable<GoodPiece> GoodPieces { get; } IQueryable<ScrapEvent> ScrapEvents { get; } IQueryable<ReworkEvent> ReworkEvents { get; } IQueryable<TagReading> TagReadings { get; } IQueryable<Alert> Alerts { get; }
    void Add<T>(T entity) where T : class; void AddRange<T>(IEnumerable<T> entities) where T : class; void Remove<T>(T entity) where T : class; Task<int> SaveChangesAsync(CancellationToken ct = default);
}
public interface IShiftResolver { Task<Shift?> ResolveAsync(DateTimeOffset occurredAt, CancellationToken ct = default); }
public interface IRealtimeNotifier { Task SendAsync(string eventName, object payload, CancellationToken ct = default); }
public interface IErpOrderImporter { string Type { get; } Task<IReadOnlyList<ErpOrderDto>> ImportAsync(ErpImportRequest request, CancellationToken ct); }
public interface IOpcMonitoringService { Task RunAsync(CancellationToken ct); }
public interface IClock { DateTimeOffset UtcNow { get; } }

public sealed record ErpOrderDto(string ErpOrderNumber, string PartNumber, string PartDescription, int RequiredQuantity, DateTimeOffset? DueDate);
public sealed record ErpImportRequest(string ConnectorType, Stream? File, string? FileName, Guid? SettingId);
public sealed record AssignOrderRequest(Guid MachineId, Guid? OperatorId);
public sealed record AssignOperationRequest(Guid MachineId, Guid? OperatorId);
public sealed record QuantityRequest(Guid ProductionOrderId, Guid MachineId, Guid? OperatorId, int Quantity, DateTimeOffset? OccurredAt);
public sealed record ScrapRequest(Guid ProductionOrderId, Guid MachineId, Guid ScrapTypeId, Guid? OperatorId, int Quantity, string? Notes, DateTimeOffset? OccurredAt, Guid? ProductionOrderOperationId = null);
public sealed record ReworkRequest(Guid ProductionOrderId, Guid MachineId, Guid? OperatorId, int Quantity, string? Reason, DateTimeOffset? OccurredAt);
public sealed record CreateRouteRequest(string PartNumber, string Name, int Version, IReadOnlyList<CreateRouteStepRequest> Steps, IReadOnlyList<CreateTransitionRequest> Transitions);
public sealed record CreateRouteStepRequest(int Sequence, Guid StationId, bool IsRequired, bool AllowsSkip, bool AllowsRework, int StandardCycleTimeSeconds, int? TransferBatchSize, bool IsFinalOperation, int CyclesPerPiece = 1);
public sealed record CreateTransitionRequest(int FromSequence, int ToSequence, bool IsAutomatic = true, bool RequiresAuthorization = false, int Priority = 0);
public sealed record ProduceOperationRequest(int Quantity, Guid? OperatorId, Guid? LotId, Guid? PieceUnitId, DateTimeOffset? OccurredAt);
public sealed record OperationTransferRequest(Guid DestinationOperationId, int Quantity, TransferType TransferType = TransferType.Manual, bool IsAutomatic = false, Guid? LotId = null, Guid? PieceUnitId = null, Guid? AuthorizedByUserId = null, string? Reason = null);
public sealed record SkipOperationRequest(Guid DestinationOperationId, Guid SkippedStationId, int Quantity, Guid StationSkipReasonId, string? Comments, Guid? AuthorizedByUserId, Guid? LotId = null, Guid? PieceUnitId = null);
public sealed record OperationReworkRequest(string Action, int Quantity, int RecoveredQuantity, int ScrapQuantity, Guid? OperatorId, string? Reason, Guid? LotId = null, Guid? PieceUnitId = null);
public sealed record HoldReleaseRequest(int Quantity, Guid? OperatorId, string? Reason, Guid? LotId = null, Guid? PieceUnitId = null);
public sealed record StartDowntimeRequest(Guid MachineId, Guid? ProductionOrderId, Guid? OperatorId, Guid? DowntimeReasonId, string? Notes, DateTimeOffset? StartedAt, bool IsAutomatic = false);
public sealed record EndDowntimeRequest(DateTimeOffset? EndedAt);
public sealed record ProductionOrderListItem(Guid Id, string ErpOrderNumber, string PartNumber, string PartDescription, string? Customer, string Priority, int RequiredQuantity, int GoodQuantity, int ScrapQuantity, int ReworkQuantity, int TotalProducedQuantity, OrderStatus Status, decimal CompletionPercent, DateTimeOffset? DueDate, TraceabilityMode TraceabilityMode);
public sealed record HourlyProductionPoint(string Hour, int Good);
public sealed record ShiftProductionPoint(string Shift, int Good, int Scrap);
public sealed record ScrapTypePoint(string Type, int Quantity);
public sealed record MachineQuantityPoint(string Machine, int Quantity);
public sealed record DowntimeReasonPoint(string Reason, decimal Minutes);
public sealed record MachineMinutesPoint(string Machine, decimal Minutes);
public sealed record OrderProgressPoint(Guid OrderId, decimal Progress, string PartNumber, int Good, int Required);
public sealed record ReworkOutcomePoint(string Name, int Value);
public sealed record DashboardChartsDto(IReadOnlyList<HourlyProductionPoint> HourlyProduction, IReadOnlyList<ShiftProductionPoint> ShiftProduction, IReadOnlyList<ScrapTypePoint> ScrapByType, IReadOnlyList<MachineQuantityPoint> ScrapByMachine, IReadOnlyList<DowntimeReasonPoint> DowntimeByReason, IReadOnlyList<MachineMinutesPoint> DowntimeByMachine, IReadOnlyList<OrderProgressPoint> OrderProgress, IReadOnlyList<ReworkOutcomePoint> ReworkOutcome);
public sealed record DashboardDto(int RunningMachines, int StoppedMachines, int OfflineMachines, int ActiveOrders, int DelayedOrders, int CompletedOrders, int GoodPieces, int OperationProductionPieces, int TotalProductionPieces, int PendingPieces, int ScrapPieces, decimal ScrapRate, decimal YieldRate, int ReworkPieces, int HeldPieces, int ActiveDowntimes, decimal DowntimeMinutes, decimal PlannedTimeMinutes, decimal UptimeMinutes, decimal StopTimeMinutes, decimal AvailabilityRate, decimal PerformanceRate, decimal QualityRate, decimal OeeRate, decimal TaktTimeSeconds, decimal PlanComplianceRate, IReadOnlyList<object> Machines, DashboardChartsDto Charts);
public sealed record DashboardFilter(DateTimeOffset? From, DateTimeOffset? To, Guid? ShiftId, bool OutsideShift, Guid? AreaId, Guid? StationId, Guid? MachineId, Guid? OrderId, string? PartNumber);
public sealed record WipStationDto(Guid StationId, string Code, string Name, int WipQuantity);
public sealed record WipCellDto(Guid StationId, Guid OperationId, string Status, int GoodQuantity, int WipQuantity, int PlannedQuantity);
public sealed record WipOrderDto(Guid OrderId, string ErpOrderNumber, string PartNumber, string PartDescription, string? Customer, int RequiredQuantity, IReadOnlyList<WipCellDto> Cells);
public sealed record WipDashboardDto(IReadOnlyList<WipStationDto> Stations, IReadOnlyList<WipOrderDto> Orders, int TotalWip);
public sealed record ReportFilter(DateTimeOffset From, DateTimeOffset To, Guid? ShiftId, Guid? AreaId, Guid? MachineId, Guid? OrderId, Guid? OperatorId);
