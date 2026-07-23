using Microsoft.EntityFrameworkCore;
using Procemmex.Application;
using Procemmex.Domain;
using Procemmex.Infrastructure.Persistence;

namespace Procemmex.Tests;

public sealed class RouteFlowTests
{
    [Fact]
    public async Task LaserAutomaticallyTransfersFirstHundredAndStationsCanRunPartially()
    {
        await using var fixture = await RouteFixture.CreateAsync(includePunch: true, automatic: true);
        var operations = fixture.Operations(); var laser = operations[0]; var bend = operations[1]; var punch = operations[2];
        await fixture.Service.ProduceGoodAsync(laser.Id, new ProduceOperationRequest(100, null, null, null, null), default);
        Assert.Equal(100, bend.InputQuantity); Assert.Equal(300, laser.PlannedQuantity - laser.OperationGoodQuantity); // source still has pending work
        await fixture.Service.ProduceGoodAsync(bend.Id, new ProduceOperationRequest(100, null, null, null, null), default);
        Assert.Equal(100, punch.InputQuantity); Assert.Equal(100, bend.OperationGoodQuantity); Assert.Equal(100, laser.OperationGoodQuantity);
    }

    [Fact]
    public async Task RouteMayOmitPunchStation()
    {
        await using var fixture = await RouteFixture.CreateAsync(includePunch: false, automatic: true);
        Assert.Equal(2, fixture.Operations().Count);
    }

    [Fact]
    public async Task AuthorizedSkipIsFullyAudited()
    {
        await using var fixture = await RouteFixture.CreateAsync(includePunch: true, automatic: false); var operations = fixture.Operations(); var laser = operations[0]; var bend = operations[1]; var punch = operations[2];
        await fixture.Service.ProduceGoodAsync(laser.Id, new ProduceOperationRequest(100, null, null, null, null), default); var userId = Guid.NewGuid(); var reason = fixture.Db.StationSkipReasons.Single();
        await fixture.Service.SkipAsync(laser.Id, new SkipOperationRequest(bend.Id, punch.StationId!.Value, 100, reason.Id, "Liberación de ingeniería", userId), default);
        var audit = fixture.Db.StationSkipEvents.Single(); Assert.Equal(userId, audit.AuthorizedByUserId); Assert.True(audit.RequiresAuthorization); Assert.Equal(OperationStatus.Skipped, punch.Status); Assert.Contains(fixture.Db.TraceabilityEvents, x => x.EventType == TraceabilityEventType.StationSkipped && x.AuthorizedByUserId == userId);
    }

    [Fact]
    public async Task IntermediateOperationCannotCompleteOrder()
    {
        await using var fixture = await RouteFixture.CreateAsync(includePunch: false, automatic: true); var laser = fixture.Operations()[0];
        await fixture.Service.ProduceGoodAsync(laser.Id, new ProduceOperationRequest(400, null, null, null, null), default);
        Assert.Equal(0, fixture.Order.FinalGoodQuantity); Assert.NotEqual(OrderStatus.Completed, fixture.Order.Status);
    }

    [Fact]
    public async Task PausedOrderRejectsGoodProduction()
    {
        await using var fixture = await RouteFixture.CreateAsync(includePunch: false, automatic: true); var operation = fixture.Operations()[0]; fixture.Order.Status = OrderStatus.Paused; await fixture.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<DomainException>(() => fixture.Service.ProduceGoodAsync(operation.Id, new ProduceOperationRequest(1, null, null, null, null), default));
        Assert.Contains("pausada", error.Message, StringComparison.OrdinalIgnoreCase); Assert.Equal(0, operation.OperationGoodQuantity); Assert.Empty(fixture.Db.GoodPieces);
    }

    [Fact]
    public async Task EventsBetweenShiftsAreOutsideShift()
    {
        await using var db = RouteFixture.CreateDb(); var resolver = new ShiftResolver(db, TimeProvider.System); var local = new DateTimeOffset(2026, 7, 13, 18, 0, 0, TimeSpan.FromHours(-6));
        Assert.Null(await resolver.ResolveAsync(local));
    }
}

internal sealed class RouteFixture : IAsyncDisposable
{
    public IndustrialDbContext Db { get; } public RouteProductionService Service { get; } public ProductionOrder Order { get; }
    private RouteFixture(IndustrialDbContext db, RouteProductionService service, ProductionOrder order) { Db = db; Service = service; Order = order; }
    public List<ProductionOrderOperation> Operations() => Db.ProductionOrderOperations.Where(x => x.ProductionOrderId == Order.Id).OrderBy(x => x.Sequence).ToList();
    public static IndustrialDbContext CreateDb() { var options = new DbContextOptionsBuilder<IndustrialDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options; var db = new IndustrialDbContext(options); db.Database.EnsureCreated(); return db; }
    public static async Task<RouteFixture> CreateAsync(bool includePunch, bool automatic)
    {
        var db = CreateDb(); var notifier = new NullNotifier(); var service = new RouteProductionService(db, new ShiftResolver(db, TimeProvider.System), notifier, new TestClock()); var stations = db.Stations.OrderBy(x => x.Code).ToList(); var laser = stations.Single(x => x.Code == "LASER"); var bend = stations.Single(x => x.Code == "DOBLADO"); var punch = stations.Single(x => x.Code == "PUNZONADO");
        var steps = includePunch ? new[] { new CreateRouteStepRequest(10, laser.Id, true, false, true, 10, 100, false), new CreateRouteStepRequest(20, bend.Id, true, false, true, 10, 100, false), new CreateRouteStepRequest(30, punch.Id, true, true, true, 10, 100, true) } : new[] { new CreateRouteStepRequest(10, laser.Id, true, false, true, 10, 100, false), new CreateRouteStepRequest(20, bend.Id, true, false, true, 10, 100, true) };
        var transitions = includePunch ? new[] { new CreateTransitionRequest(10, 20, automatic), new CreateTransitionRequest(20, 30, automatic) } : new[] { new CreateTransitionRequest(10, 20, automatic) }; var route = await service.CreateRouteAsync(new CreateRouteRequest($"P-{Guid.NewGuid():N}", "Ruta prueba", 1, steps, transitions), default); var order = new ProductionOrder { ErpOrderNumber = Guid.NewGuid().ToString("N"), PartNumber = route.PartNumber, RequiredQuantity = 400 }; db.Add(order); await db.SaveChangesAsync(); await service.InitializeOrderAsync(order.Id, route.Id, default); return new RouteFixture(db, service, order);
    }
    public ValueTask DisposeAsync() => Db.DisposeAsync();
}
internal sealed class NullNotifier : IRealtimeNotifier { public Task SendAsync(string eventName, object payload, CancellationToken ct = default) => Task.CompletedTask; }
internal sealed class TestClock : IClock { public DateTimeOffset UtcNow => new(2026, 7, 13, 18, 0, 0, TimeSpan.Zero); }
