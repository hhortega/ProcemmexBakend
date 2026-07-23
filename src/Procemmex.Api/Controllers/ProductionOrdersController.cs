using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Api.Controllers;

[ApiController, Route("api/production-orders")]
public sealed class ProductionOrdersController(IIndustrialData db, ProductionService production, RouteProductionService routes) : ControllerBase
{
    [HttpGet] public async Task<IReadOnlyList<ProductionOrderListItem>> List(CancellationToken ct) => await db.ProductionOrders.OrderByDescending(x => x.CreatedAt).Select(x => ProductionService.ToItem(x)).ToListAsync(ct);
    [HttpGet("{id:guid}")] public async Task<ActionResult<ProductionOrder>> Get(Guid id, CancellationToken ct) => await db.ProductionOrders.Include(x => x.MachineAssignments).FirstOrDefaultAsync(x => x.Id == id, ct) is { } item ? item : NotFound();
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Supervision)]
    [HttpPost] public async Task<ActionResult<ProductionOrder>> Create(CreateProductionOrder request, CancellationToken ct) { if (request.RequiredQuantity <= 0) return BadRequest("RequiredQuantity debe ser mayor que cero."); var product = await db.Products.FirstOrDefaultAsync(x => x.PartNumber == request.PartNumber && x.IsActive, ct); if (product is null) return BadRequest("El producto no existe o está inactivo."); var routeId = request.PartRouteId ?? await db.PartRoutes.Where(x => x.ProductId == product.Id && x.IsActive).OrderByDescending(x => x.Version).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct); if (!routeId.HasValue) return BadRequest("El producto no tiene una ruta de fabricación activa."); var item = new ProductionOrder { ErpOrderNumber = request.ErpOrderNumber.Trim(), PartNumber = product.PartNumber, PartDescription = product.Description, Customer = request.Customer?.Trim() ?? product.Client, Priority = request.Priority, RequiredQuantity = request.RequiredQuantity, DueDate = request.DueDate, TraceabilityMode = product.TraceabilityMode, Status = request.InitialStatus }; db.Add(item); await db.SaveChangesAsync(ct); await routes.InitializeOrderAsync(item.Id, routeId, ct); return CreatedAtAction(nameof(Get), new { item.Id }, item); }
    [Authorize(Policy = Procemmex.Api.Security.AuthorizationPolicies.Supervision), HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductionOrder>> Update(Guid id, UpdateProductionOrder request, CancellationToken ct)
    {
        var item = await db.ProductionOrders.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.Status != OrderStatus.Pending) return Conflict("Sólo se pueden editar órdenes que se encuentren en estado pendiente.");
        var folio = request.ErpOrderNumber.Trim();
        if (string.IsNullOrWhiteSpace(folio)) return BadRequest("El folio de la orden es obligatorio.");
        if (await db.ProductionOrders.AnyAsync(x => x.Id != id && x.ErpOrderNumber == folio, ct)) return Conflict("Ya existe otra orden con ese folio.");
        if (request.RequiredQuantity < item.RequiredQuantity) return Conflict($"La cantidad no puede reducirse de {item.RequiredQuantity}; la orden ya tiene su flujo de material inicializado.");
        if (request.RequiredQuantity < item.FinalGoodQuantity) return Conflict("La cantidad requerida no puede ser menor que las piezas finales buenas.");
        if (request.Status is OrderStatus.Completed or OrderStatus.Closed && item.FinalGoodQuantity < request.RequiredQuantity) return Conflict("La orden no puede marcarse como terminada mientras falten piezas buenas.");
        var operations = await db.ProductionOrderOperations.Where(x => x.ProductionOrderId == id).OrderBy(x => x.Sequence).ToListAsync(ct);
        if (request.RequiredQuantity > item.RequiredQuantity)
        {
            foreach (var operation in operations) operation.EnsurePlannedQuantity(request.RequiredQuantity);
            if (operations.Count > 0) operations[0].EnsureInputQuantity(request.RequiredQuantity + operations[0].ScrapQuantity);
        }
        item.ErpOrderNumber = folio;
        item.Customer = string.IsNullOrWhiteSpace(request.Customer) ? null : request.Customer.Trim();
        item.Priority = request.Priority.Trim();
        item.RequiredQuantity = request.RequiredQuantity;
        item.DueDate = request.DueDate;
        item.Status = request.Status;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(item);
    }
    [HttpPost("{id:guid}/assign")] public Task<MachineAssignment> Assign(Guid id, AssignOrderRequest request, CancellationToken ct) => production.AssignAsync(id, request, ct);
    [HttpPost("{id:guid}/start")] public async Task<IActionResult> Start(Guid id, CancellationToken ct) { await production.StartAsync(id, ct); return NoContent(); }
    [HttpPost("{id:guid}/pause")] public async Task<IActionResult> Pause(Guid id, CancellationToken ct) { await production.PauseAsync(id, ct); return NoContent(); }
    [HttpPost("{id:guid}/close")] public async Task<IActionResult> Close(Guid id, CancellationToken ct) { await production.CloseAsync(id, ct); return NoContent(); }
    [HttpPost("good-pieces")] public async Task<IActionResult> Good(QuantityRequest request, CancellationToken ct) { await production.RegisterGoodAsync(request, ct); return NoContent(); }
    [HttpGet("{id:guid}/operations")] public Task<List<ProductionOrderOperation>> Operations(Guid id, CancellationToken ct) => db.ProductionOrderOperations.Where(x => x.ProductionOrderId == id).OrderBy(x => x.Sequence).ToListAsync(ct);
    [HttpGet("{id:guid}/lots")] public Task<List<ProductionLot>> Lots(Guid id, CancellationToken ct) => db.ProductionLots.Where(x => x.ProductionOrderId == id).OrderBy(x => x.CreatedAt).ToListAsync(ct);
    [HttpPost("{id:guid}/lots")] public async Task<ActionResult<ProductionLot>> CreateLot(Guid id, CreateProductionLot request, CancellationToken ct) { var order = await db.ProductionOrders.FirstOrDefaultAsync(x => x.Id == id, ct); if (order is null) return NotFound(); if (order.TraceabilityMode != TraceabilityMode.Lot) return BadRequest("La orden no utiliza trazabilidad por lote."); if (request.InitialQuantity <= 0) return BadRequest("La cantidad inicial debe ser mayor que cero."); var lotNumber = request.LotNumber.Trim(); if (string.IsNullOrWhiteSpace(lotNumber)) return BadRequest("El número de lote es obligatorio."); if (await db.ProductionLots.AnyAsync(x => x.ProductionOrderId == id && x.LotNumber == lotNumber, ct)) return Conflict("Ya existe ese número de lote para la orden."); var assigned = await db.ProductionLots.Where(x => x.ProductionOrderId == id).SumAsync(x => (int?)x.InitialQuantity, ct) ?? 0; if (assigned + request.InitialQuantity > order.RequiredQuantity) return Conflict($"La cantidad total de lotes excedería las {order.RequiredQuantity} piezas requeridas."); var item = new ProductionLot { ProductionOrderId = id, LotNumber = lotNumber, InitialQuantity = request.InitialQuantity }; db.Add(item); await db.SaveChangesAsync(ct); return Ok(item); }
    [HttpGet("{id:guid}/pieces")] public Task<List<PieceUnit>> Pieces(Guid id, CancellationToken ct) => db.PieceUnits.Where(x => x.ProductionOrderId == id).OrderBy(x => x.CreatedAt).ToListAsync(ct);
    [HttpPost("{id:guid}/pieces")] public async Task<ActionResult<PieceUnit>> CreatePiece(Guid id, CreatePieceUnit request, CancellationToken ct) { var order = await db.ProductionOrders.FirstOrDefaultAsync(x => x.Id == id, ct); if (order is null) return NotFound(); if (order.TraceabilityMode != TraceabilityMode.IndividualPiece) return BadRequest("La orden no utiliza trazabilidad individual."); var serial = request.SerialNumber.Trim(); if (string.IsNullOrWhiteSpace(serial)) return BadRequest("El número de serie es obligatorio."); if (await db.PieceUnits.AnyAsync(x => x.SerialNumber == serial, ct)) return Conflict("El número de serie ya existe."); if (await db.PieceUnits.CountAsync(x => x.ProductionOrderId == id, ct) >= order.RequiredQuantity) return Conflict($"La orden ya tiene sus {order.RequiredQuantity} números de serie requeridos."); var item = new PieceUnit { ProductionOrderId = id, LotId = request.LotId, SerialNumber = serial, Status = PieceUnitStatus.Created }; db.Add(item); await db.SaveChangesAsync(ct); return Ok(item); }
    [HttpPost("{id:guid}/operations/{operationId:guid}/assign")] public async Task<IActionResult> AssignOperation(Guid id, Guid operationId, AssignOperationRequest request, CancellationToken ct) { await routes.AssignAsync(id, operationId, request, ct); return NoContent(); }
}
public sealed record CreateProductionOrder(string ErpOrderNumber, string PartNumber, string PartDescription, int RequiredQuantity, DateTimeOffset? DueDate, TraceabilityMode TraceabilityMode = TraceabilityMode.Quantity, Guid? PartRouteId = null, string? Customer = null, string Priority = "Medium", OrderStatus InitialStatus = OrderStatus.Pending);
public sealed record UpdateProductionOrder(string ErpOrderNumber, string? Customer, string Priority, int RequiredQuantity, DateTimeOffset? DueDate, OrderStatus Status);
public sealed record CreateProductionLot(string LotNumber, int InitialQuantity);
public sealed record CreatePieceUnit(string SerialNumber, Guid? LotId = null);
