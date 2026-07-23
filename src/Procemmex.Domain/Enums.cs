namespace Procemmex.Domain;

public enum OrderStatus { Pending, Assigned, Running, Paused, Completed, Closed, Cancelled }
public enum MachineStatus { Unknown, Idle, Running, Stopped, Offline, Alarm }
public enum ProductionEventType { OrderStarted, OrderPaused, OrderClosed, GoodPiece, Scrap, Rework, DowntimeStarted, DowntimeEnded }
public enum OpcTagPurpose { GoodCounter, ScrapCounter, MachineRunning, Alarm, CycleTime, PartNumber, Other }
public enum AlertSeverity { Info, Warning, Critical }
public enum ErpConnectorType { Api, Sql, Csv, Xlsx }
public enum TraceabilityMode { Quantity, Lot, IndividualPiece }
public enum OperationStatus { Pending, Ready, Running, Paused, Completed, Skipped, Held }
public enum TransferType { Automatic, Manual, StationSkip, ReworkReturn, Adjustment }
public enum TraceabilityEventType { OrderAssigned, OperationStarted, QuantityProduced, QuantityTransferred, StationSkipped, ReworkStarted, ReworkCompleted, ScrapDeclared, Hold, Release, FinalCompletion }
public enum ShiftClassification { Regular, OutsideShift }
public enum PieceUnitStatus { Created, InProcess, Held, Completed, Scrapped }
