using Procemmex.Application;
using Procemmex.Domain;

namespace Procemmex.Tests;

public sealed class DomainRulesTests
{
    [Fact]
    public void FourHundredFinalGoodAreRequiredEvenWithScrap()
    {
        var order = new ProductionOrder { RequiredQuantity = 400 };
        order.AddScrap(20); order.AddFinalGood(399); order.EvaluateCompletion(true);
        Assert.NotEqual(OrderStatus.Completed, order.Status);
        order.AddFinalGood(1); order.EvaluateCompletion(true);
        Assert.Equal(OrderStatus.Completed, order.Status); Assert.Equal(400, order.FinalGoodQuantity); Assert.Equal(20, order.ScrapQuantity);
    }

    [Fact]
    public void ReworkedPieceIsNotAnAdditionalPhysicalPiece()
    {
        var operation = new ProductionOrderOperation { PlannedQuantity = 10 };
        operation.Receive(10); operation.ProduceGood(10); operation.StartRework(1);
        Assert.Equal(9, operation.OperationGoodQuantity);
        operation.CompleteRework(1, 0);
        Assert.Equal(10, operation.OperationGoodQuantity); Assert.Equal(1, operation.ReworkInputQuantity); Assert.Equal(1, operation.ReworkRecoveredQuantity); Assert.Equal(1, operation.ReworkCycles);
    }

    [Fact]
    public void DownstreamOperationCannotProduceMoreThanReceivedFromPreviousStation()
    {
        var operation = new ProductionOrderOperation { PlannedQuantity = 100 };
        Assert.Throws<DomainException>(() => operation.ProduceGood(1));
        operation.Receive(10); operation.ProduceGood(10);
        Assert.Equal(10, operation.OperationGoodQuantity);
        Assert.Throws<DomainException>(() => operation.ProduceGood(1));
    }

    [Fact]
    public void ScrapConsumesMaterialButDoesNotReduceTheGoodPieceTarget()
    {
        var order = new ProductionOrder { RequiredQuantity = 500 };
        var operation = new ProductionOrderOperation { PlannedQuantity = 500 };
        operation.Receive(500); operation.ProduceGood(50); operation.DeclareScrap(1);
        order.AddScrap(1);

        Assert.Equal(500, order.RequiredQuantity);
        Assert.Equal(1, order.ScrapQuantity);
        Assert.Equal(1, operation.ScrapQuantity);
        Assert.Equal(449, operation.InputQuantity - operation.OperationGoodQuantity - operation.ScrapQuantity);
        Assert.Throws<DomainException>(() => operation.DeclareScrap(450));
    }

    [Fact]
    public void ScrapReplacementAddsPhysicalProductionWithoutReducingGoodTarget()
    {
        var order = new ProductionOrder { RequiredQuantity = 500 };
        var first = new ProductionOrderOperation { PlannedQuantity = 500, Status = OperationStatus.Completed };
        first.Receive(500); first.ProduceGood(500);
        order.AddFinalGood(494); order.AddScrap(6);
        first.EnsurePlannedQuantity(506); first.EnsureInputQuantity(506);

        Assert.Equal(500, order.RequiredQuantity);
        Assert.Equal(500, order.TotalProducedQuantity);
        Assert.Equal(506, first.PlannedQuantity);
        Assert.Equal(506, first.InputQuantity);
        Assert.NotEqual(OperationStatus.Completed, first.Status);
        first.ProduceGood(6); order.AddFinalGood(6); order.EvaluateCompletion(true);
        Assert.Equal(500, order.FinalGoodQuantity);
        Assert.Equal(6, order.ScrapQuantity);
        Assert.Equal(506, order.TotalProducedQuantity);
        Assert.Equal(OrderStatus.Completed, order.Status);
    }

    [Fact]
    public void CounterRestartDoesNotCreateFalseProduction()
    {
        var tracker = new OpcCounterDeltaTracker(); var tag = Guid.NewGuid();
        Assert.False(tracker.TryGetDelta(tag, 100, out _)); Assert.True(tracker.TryGetDelta(tag, 110, out var delta)); Assert.Equal(10, delta);
        Assert.False(tracker.TryGetDelta(tag, 0, out _)); Assert.True(tracker.TryGetDelta(tag, 3, out delta)); Assert.Equal(3, delta);
    }

    [Fact]
    public void CounterRolloverAt32000PreservesProducedPieces()
    {
        var tracker = new OpcCounterDeltaTracker(); var tag = Guid.NewGuid();
        tracker.Seed(tag, 31998);
        Assert.True(tracker.TryGetDelta(tag, 2, out var delta));
        Assert.Equal(4, delta);
    }

    [Fact]
    public void CounterRolloverFromMaximumDoesNotCountTheResetAsAPiece()
    {
        var tracker = new OpcCounterDeltaTracker(); var tag = Guid.NewGuid();
        tracker.Seed(tag, 32000);
        Assert.False(tracker.TryGetDelta(tag, 0, out _));
        Assert.True(tracker.TryGetDelta(tag, 1, out var delta));
        Assert.Equal(1, delta);
    }

    [Fact]
    public void CounterDecreaseOutsideRolloverWindowIsAnUnexpectedRestart()
    {
        var tracker = new OpcCounterDeltaTracker(); var tag = Guid.NewGuid();
        tracker.Seed(tag, 25000);
        Assert.False(tracker.TryGetDelta(tag, 20, out _));
        Assert.True(tracker.TryGetDelta(tag, 23, out var delta));
        Assert.Equal(3, delta);
    }

    [Fact]
    public void PersistedCounterBaselineRecoversPiecesProducedWhileWorkerWasOffline()
    {
        var tracker = new OpcCounterDeltaTracker(); var tag = Guid.NewGuid();
        tracker.Seed(tag, 120);
        Assert.True(tracker.TryGetDelta(tag, 126, out var delta));
        Assert.Equal(6, delta);
    }

    [Fact]
    public void BadOpcQualityNeverAffectsProduction() => Assert.False(OpcReadingPolicy.CanAffectProduction(false));

    [Fact]
    public void OpcCyclesAccumulateUntilACompletePieceExists()
    {
        var operation = new ProductionOrderOperation();
        operation.Receive(10);

        Assert.Equal(0, operation.RegisterOpcCycles(1, 3));
        Assert.Equal(1, operation.PendingOpcCycles);
        Assert.Equal(0, operation.RegisterOpcCycles(1, 3));
        Assert.Equal(2, operation.PendingOpcCycles);
        Assert.Equal(1, operation.RegisterOpcCycles(1, 3));
        Assert.Equal(0, operation.PendingOpcCycles);
    }

    [Fact]
    public void OpcCyclesKeepRemainderWhenSeveralPiecesComplete()
    {
        var operation = new ProductionOrderOperation();
        operation.Receive(10);

        Assert.Equal(2, operation.RegisterOpcCycles(7, 3));
        Assert.Equal(1, operation.PendingOpcCycles);
    }

    [Fact]
    public void OpcCyclesCannotProduceBeyondAvailableMaterial()
    {
        var operation = new ProductionOrderOperation();
        operation.Receive(2);

        Assert.Equal(2, operation.RegisterOpcCycles(20, 3));
        Assert.Equal(0, operation.PendingOpcCycles);
    }

    [Fact]
    public void OpcCycleMultiplierProducesSelectedBatch()
    {
        var operation = new ProductionOrderOperation();
        operation.Receive(10);

        Assert.Equal(2, operation.RegisterOpcCycles(3, 3, 2));
        Assert.Equal(0, operation.PendingOpcCycles);
    }

    [Fact]
    public void OpcCycleMultiplierNeverSplitsOrExceedsBatch()
    {
        var operation = new ProductionOrderOperation();
        operation.Receive(3);

        Assert.Equal(2, operation.RegisterOpcCycles(6, 3, 2));
        Assert.Equal(0, operation.PendingOpcCycles);
    }
}
