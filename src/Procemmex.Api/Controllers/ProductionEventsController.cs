using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Execution)]
public sealed class ProductionEventsController(IIndustrialData db, ProductionService production) : ControllerBase
{
    [HttpGet("api/scrap-events")] public Task<List<ScrapEvent>> Scrap([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken ct) => db.ScrapEvents.Where(x => (!from.HasValue || x.OccurredAt >= from) && (!to.HasValue || x.OccurredAt < to)).ToListAsync(ct);
    [HttpPost("api/scrap-events")] public async Task<IActionResult> Scrap(ScrapRequest request, CancellationToken ct) { await production.RegisterScrapAsync(request, ct); return NoContent(); }
    [HttpGet("api/rework-events")] public Task<List<ReworkEvent>> Rework(CancellationToken ct) => db.ReworkEvents.OrderByDescending(x => x.OccurredAt).Take(1000).ToListAsync(ct);
    [HttpPost("api/rework-events")] public async Task<IActionResult> Rework(ReworkRequest request, CancellationToken ct) { await production.RegisterReworkAsync(request, ct); return NoContent(); }
    [HttpGet("api/downtime-events")] public Task<List<DowntimeEvent>> Downtime(CancellationToken ct) => db.DowntimeEvents.OrderByDescending(x => x.StartedAt).Take(1000).ToListAsync(ct);
    [HttpPost("api/downtime-events")] public Task<DowntimeEvent> Downtime(StartDowntimeRequest request, CancellationToken ct) => production.StartDowntimeAsync(request, ct);
    [HttpPost("api/downtime-events/{id:guid}/end")] public async Task<IActionResult> End(Guid id, EndDowntimeRequest request, CancellationToken ct) { await production.EndDowntimeAsync(id, request, ct); return NoContent(); }
    [HttpPatch("api/downtime-events/{id:guid}/classification")]
    public async Task<ActionResult<DowntimeEvent>> Classify(Guid id, ClassifyDowntimeRequest request, CancellationToken ct)
    {
        var item = await db.DowntimeEvents.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!await db.DowntimeReasons.AnyAsync(x => x.Id == request.DowntimeReasonId && x.IsActive, ct))
            return BadRequest("El motivo de paro no existe o está inactivo.");

        item.DowntimeReasonId = request.DowntimeReasonId;
        await db.SaveChangesAsync(ct);
        return Ok(item);
    }
}

public sealed record ClassifyDowntimeRequest(Guid DowntimeReasonId);
