using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Procemmex.Application;

namespace Procemmex.Api.Controllers;

[ApiController]
public sealed class ReportsController(ReportingService reports) : ControllerBase
{
    [HttpGet("api/dashboard")] public DashboardDto Dashboard([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] Guid? shiftId, [FromQuery] bool outsideShift, [FromQuery] Guid? areaId, [FromQuery] Guid? stationId, [FromQuery] Guid? machineId, [FromQuery] Guid? orderId, [FromQuery] string? partNumber) => reports.Dashboard(new DashboardFilter(from, to, shiftId, outsideShift, areaId, stationId, machineId, orderId, partNumber));
    [HttpGet("api/dashboard/wip")] public WipDashboardDto Wip([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] Guid? shiftId, [FromQuery] bool outsideShift, [FromQuery] Guid? areaId, [FromQuery] Guid? stationId, [FromQuery] Guid? machineId, [FromQuery] Guid? orderId, [FromQuery] string? partNumber) => reports.Wip(new DashboardFilter(from, to, shiftId, outsideShift, areaId, stationId, machineId, orderId, partNumber));
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Supervision), HttpGet("api/reports")] public object Report([FromQuery] DateTimeOffset from, [FromQuery] DateTimeOffset to, [FromQuery] Guid? shiftId, [FromQuery] Guid? areaId, [FromQuery] Guid? machineId, [FromQuery] Guid? orderId, [FromQuery] Guid? operatorId) => reports.Report(new ReportFilter(from, to, shiftId, areaId, machineId, orderId, operatorId));
}
