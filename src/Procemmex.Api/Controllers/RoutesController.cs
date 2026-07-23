using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/routes"), Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Supervision)]
public sealed class RoutesController(IIndustrialData db, RouteProductionService routes) : ControllerBase
{
    [HttpGet] public Task<List<PartRoute>> Get(CancellationToken ct) => db.PartRoutes.Include(x => x.Steps).OrderBy(x => x.PartNumber).ThenByDescending(x => x.Version).ToListAsync(ct);
    [HttpPost] public async Task<ActionResult<PartRoute>> Post(CreateRouteRequest request, CancellationToken ct) => Ok(await routes.CreateRouteAsync(request, ct));
    [HttpGet("by-part/{partNumber}")] public async Task<ActionResult<PartRoute>> ByPart(string partNumber, CancellationToken ct) => await db.PartRoutes.Include(x => x.Steps).Where(x => x.PartNumber == partNumber && x.IsActive).OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct) is { } route ? route : NotFound();
}
