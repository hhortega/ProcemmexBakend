using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/products"), Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Supervision)]
public sealed class ProductsController(IIndustrialData db, RouteProductionService routeService) : ControllerBase
{
    [HttpGet]
    public Task<List<ProductDto>> Get(CancellationToken ct) => db.Products
        .OrderBy(x => x.PartNumber)
        .Select(x => new ProductDto(x.Id, x.PartNumber, x.Description, x.Client, x.Family, x.Revision, x.TraceabilityMode, x.IsActive,
            x.Routes.OrderByDescending(r => r.Version).Select(r => new ProductRouteDto(r.Id, r.Name, r.Version, r.IsActive,
                r.Steps.OrderBy(s => s.Sequence).Select(s => new ProductRouteStepDto(s.Id, s.Sequence, s.StationId, s.Station!.Name, s.IsRequired, s.AllowsSkip, s.AllowsRework, s.StandardCycleTimeSeconds, s.TransferBatchSize, s.IsFinalOperation, s.CyclesPerPiece)).ToList())).ToList()))
        .ToListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(SaveProductRoute request, CancellationToken ct)
    {
        var partNumber = request.PartNumber.Trim();
        if (string.IsNullOrWhiteSpace(partNumber) || string.IsNullOrWhiteSpace(request.Description)) return BadRequest("Código de parte y descripción son obligatorios.");
        if (request.Steps.Count == 0) return BadRequest("La ruta debe contener al menos una operación.");
        if (await db.Products.AnyAsync(x => x.PartNumber == partNumber, ct)) return Conflict("Ya existe un producto con el mismo código de parte.");
        if (request.Steps.Count(x => x.IsFinalOperation) != 1) return BadRequest("La ruta debe tener exactamente una operación final.");
        var stationIds = request.Steps.Select(x => x.StationId).Distinct().ToList();
        if (await db.Stations.CountAsync(x => stationIds.Contains(x.Id) && x.IsActive, ct) != stationIds.Count) return BadRequest("Una o más estaciones no existen o están inactivas.");

        var product = new Product { PartNumber = partNumber, Description = request.Description.Trim(), Client = Clean(request.Client), Family = Clean(request.Family), Revision = string.IsNullOrWhiteSpace(request.Revision) ? "A" : request.Revision.Trim(), TraceabilityMode = request.TraceabilityMode == TraceabilityMode.IndividualPiece ? TraceabilityMode.Quantity : request.TraceabilityMode, IsActive = request.IsActive };
        db.Add(product); await db.SaveChangesAsync(ct);
        var route = await routeService.CreateRouteAsync(ToRouteRequest(request, partNumber, 1), ct); route.ProductId = product.Id; await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { product.Id }, product.Id);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveProductRoute request, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == id, ct); if (product is null) return NotFound();
        var partNumber = request.PartNumber.Trim();
        if (await db.Products.AnyAsync(x => x.Id != id && x.PartNumber == partNumber, ct)) return Conflict("Ya existe otro producto con el mismo código de parte.");
        if (request.Steps.Count == 0 || request.Steps.Count(x => x.IsFinalOperation) != 1) return BadRequest("La ruta debe contener operaciones y exactamente una operación final.");
        var currentRoutes = await db.PartRoutes.Where(x => x.ProductId == id).ToListAsync(ct); foreach (var old in currentRoutes) old.IsActive = false;
        var version = currentRoutes.Count == 0 ? 1 : currentRoutes.Max(x => x.Version) + 1;
        product.PartNumber = partNumber; product.Description = request.Description.Trim(); product.Client = Clean(request.Client); product.Family = Clean(request.Family); product.Revision = request.Revision.Trim(); product.TraceabilityMode = request.TraceabilityMode == TraceabilityMode.IndividualPiece ? TraceabilityMode.Quantity : request.TraceabilityMode; product.IsActive = request.IsActive; product.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); var route = await routeService.CreateRouteAsync(ToRouteRequest(request, partNumber, version), ct); route.ProductId = id; await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == id, ct); if (product is null) return NotFound();
        var used = await db.ProductionOrders.AnyAsync(x => x.PartNumber == product.PartNumber, ct);
        if (used) { product.IsActive = false; product.UpdatedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); return Ok(new { message = "El producto tiene órdenes y fue desactivado para conservar la trazabilidad." }); }
        var routes = await db.PartRoutes.Where(x => x.ProductId == id).ToListAsync(ct); foreach (var route in routes) route.IsActive = false;
        product.IsActive = false; product.UpdatedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); return NoContent();
    }

    private static CreateRouteRequest ToRouteRequest(SaveProductRoute x, string partNumber, int version) => new(partNumber, string.IsNullOrWhiteSpace(x.RouteName) ? $"Ruta {partNumber}" : x.RouteName.Trim(), version,
        x.Steps.Select((s, i) => new CreateRouteStepRequest((i + 1) * 10, s.StationId, s.IsRequired, s.AllowsSkip, s.AllowsRework, s.StandardCycleTimeSeconds, s.TransferBatchSize, s.IsFinalOperation, s.CyclesPerPiece)).ToList(),
        x.Steps.Zip(x.Steps.Skip(1), (a, b) => new CreateTransitionRequest(x.Steps.IndexOf(a) * 10 + 10, x.Steps.IndexOf(b) * 10 + 10, true)).ToList());
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record SaveProductRoute(string PartNumber, string Description, string? Client, string? Family, string Revision, TraceabilityMode TraceabilityMode, bool IsActive, string RouteName, List<SaveProductRouteStep> Steps);
public sealed record SaveProductRouteStep(Guid StationId, bool IsRequired, bool AllowsSkip, bool AllowsRework, int StandardCycleTimeSeconds, int? TransferBatchSize, bool IsFinalOperation, int CyclesPerPiece = 1);
public sealed record ProductDto(Guid Id, string PartNumber, string Description, string? Client, string? Family, string Revision, TraceabilityMode TraceabilityMode, bool IsActive, List<ProductRouteDto> Routes);
public sealed record ProductRouteDto(Guid Id, string Name, int Version, bool IsActive, List<ProductRouteStepDto> Steps);
public sealed record ProductRouteStepDto(Guid Id, int Sequence, Guid StationId, string StationName, bool IsRequired, bool AllowsSkip, bool AllowsRework, int StandardCycleTimeSeconds, int? TransferBatchSize, bool IsFinalOperation, int CyclesPerPiece);
