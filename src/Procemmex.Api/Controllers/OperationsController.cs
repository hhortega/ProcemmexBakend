using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Execution)]
public sealed class OperationsController(IIndustrialData db, RouteProductionService routes) : ControllerBase
{
    [HttpPost("api/operations/{id:guid}/produce")] public async Task<IActionResult> Produce(Guid id, ProduceOperationRequest request, CancellationToken ct) { await routes.ProduceGoodAsync(id, request, ct); return NoContent(); }
    [HttpPut("api/operations/{id:guid}/pieces-per-cycle")]
    public async Task<IActionResult> SetPiecesPerCycle(Guid id, SetPiecesPerCycleRequest request, CancellationToken ct)
    {
        var operation = await db.ProductionOrderOperations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (operation is null) return NotFound(new { message = "La operación no existe." });
        if (operation.Status is OperationStatus.Completed or OperationStatus.Skipped) return Conflict(new { message = "Una operación terminada no puede cambiar su cantidad por ciclo." });
        operation.SetPiecesPerCycle(request.PiecesPerCycle);
        await db.SaveChangesAsync(ct);
        return Ok(new { operation.Id, operation.PiecesPerCycle });
    }
    [HttpPost("api/operations/{id:guid}/transfer")] public Task<OperationTransfer> Transfer(Guid id, OperationTransferRequest request, CancellationToken ct) => routes.TransferAsync(id, request, ct);
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Supervision), HttpPost("api/operations/{id:guid}/skip")] public Task<StationSkipEvent> Skip(Guid id, SkipOperationRequest request, CancellationToken ct) => routes.SkipAsync(id, request, ct);
    [HttpPost("api/operations/{id:guid}/rework")] public async Task<IActionResult> Rework(Guid id, OperationReworkRequest request, CancellationToken ct) { await routes.ReworkAsync(id, request, ct); return NoContent(); }
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Quality), HttpPost("api/operations/{id:guid}/hold")] public async Task<IActionResult> Hold(Guid id, HoldReleaseRequest request, CancellationToken ct) { await routes.SetHoldAsync(id, true, request, ct); return NoContent(); }
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Quality), HttpPost("api/operations/{id:guid}/release")] public async Task<IActionResult> Release(Guid id, HoldReleaseRequest request, CancellationToken ct) { await routes.SetHoldAsync(id, false, request, ct); return NoContent(); }
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Quality), HttpGet("api/production-orders/{id:guid}/traceability")] public Task<List<TraceabilityEvent>> ByOrder(Guid id, CancellationToken ct) => db.TraceabilityEvents.Where(x => x.ProductionOrderId == id).OrderBy(x => x.OccurredAt).ToListAsync(ct);
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Quality), HttpGet("api/lots/{id:guid}/traceability")] public Task<List<TraceabilityEvent>> ByLot(Guid id, CancellationToken ct) => db.TraceabilityEvents.Where(x => x.LotId == id).OrderBy(x => x.OccurredAt).ToListAsync(ct);
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Quality), HttpGet("api/pieces/{id:guid}/traceability")] public Task<List<TraceabilityEvent>> ByPiece(Guid id, CancellationToken ct) => db.TraceabilityEvents.Where(x => x.PieceUnitId == id).OrderBy(x => x.OccurredAt).ToListAsync(ct);
}

public sealed record SetPiecesPerCycleRequest(int PiecesPerCycle);
