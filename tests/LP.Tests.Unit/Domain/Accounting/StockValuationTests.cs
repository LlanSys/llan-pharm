using LP.Domain.Features.Accounting.Stock;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Stock.Enums;

namespace LP.Tests.Unit.Domain.Accounting;

public sealed class StockValuationTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReceiptsMoveTheWeightedAverage()
    {
        var first = ValuationState.Empty.Add(100, 10m);
        var second = first.State.Add(50, 13m);

        Assert.Equal(1_000m, first.Amount);
        Assert.Equal(650m, second.Amount);
        Assert.Equal(new ValuationState(150, 1_650m, 11m), second.State);
    }

    [Fact]
    public void IssuesTakeTheAverageAndTheLastUnitTakesWhatIsLeft()
    {
        // Three units at 10.00 total: the average is 3.333333, so rounding must not strand a cent.
        var held = ValuationState.Empty.Add(3, 10m / 3).State;
        var one = held.Remove(1);
        var rest = one.State.Remove(2);

        Assert.Equal(10m, held.Value);
        Assert.Equal(3.33m, one.Amount);
        Assert.Equal(6.67m, rest.Amount);
        Assert.Equal(0, rest.State.Quantity);
        Assert.Equal(0m, rest.State.Value);
    }

    [Fact]
    public void TheAverageSurvivesRunningOutAndPricesAnUncostedIncrease()
    {
        var empty = ValuationState.Empty.Add(10, 4.5m).State.Remove(10).State;
        var found = empty.Add(4, null);

        Assert.Equal(4.5m, empty.AverageCost);
        Assert.Null(found.Error);
        Assert.Equal(18m, found.Amount);
    }

    [Fact]
    public void AProductWithNoCostIsRefusedRatherThanGuessed()
    {
        var result = ValuationState.Empty.Add(5, null);

        Assert.Equal(ValuationErrors.UnknownCost, result.Error);
        Assert.Equal(ValuationState.Empty, result.State);
    }

    [Fact]
    public void StockCannotGoBelowZero()
    {
        var held = ValuationState.Empty.Add(5, 2m).State;

        Assert.Equal(ValuationErrors.NegativeQuantity, held.Remove(6).Error);
        Assert.Equal(held, held.Remove(6).State);
    }

    [Fact]
    public void MeasuringATransferLeavesTheOwnerValuationAlone()
    {
        var held = ValuationState.Empty.Add(40, 2.5m).State;
        var measured = held.Measure(10);

        Assert.Equal(25m, measured.Amount);
        Assert.Equal(held, measured.State);
    }

    [Fact]
    public void AWriteDownLowersValueAndAverageButNotQuantity()
    {
        var held = ValuationState.Empty.Add(200, 18.5m).State;
        var written = held.WriteDown(450m);

        Assert.Equal(new ValuationState(200, 3_250m, 16.25m), written.State);
        Assert.NotNull(held.WriteDown(3_700.01m).Error);
        Assert.NotNull(held.WriteDown(0.001m).Error);
        Assert.NotNull(ValuationState.Empty.WriteDown(1m).Error);
    }

    [Fact]
    public void TransitLotsClearAtTheValueTheyLeftWith()
    {
        var lot = new StockTransitLot(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "test");
        lot.Issue(3, 10m, "test", Now);

        Assert.Equal(3.33m, lot.ValueOf(1));
        Assert.Null(lot.ValueOf(4));
        lot.Clear(1, 3.33m, "test", Now);
        Assert.Equal(6.67m, lot.ValueOf(2));
        lot.Clear(2, 6.67m, "test", Now);
        Assert.Equal(0, lot.Quantity);
        Assert.Equal(0m, lot.Value);
        Assert.Throws<InvalidOperationException>(() => lot.Clear(1, 0m, "test", Now));
    }

    [Fact]
    public void APostedStockOccurrenceIsFinal()
    {
        var item = Item();
        item.MarkFailed("No account is mapped to posting role inventory.", "system", Now);
        Assert.Equal(StockPostingStatus.Failed, item.Status);
        Assert.Equal(1, item.Attempts);

        item.MarkPosted(Guid.CreateVersion7(), 120m, "system", Now);
        Assert.Equal(StockPostingStatus.Posted, item.Status);
        Assert.True(item.ValuationApplied);
        Assert.Null(item.StatusReason);
        Assert.Throws<InvalidOperationException>(() => item.MarkFailed("again", "system", Now));
        Assert.Throws<InvalidOperationException>(() => item.Wait("again", "system", Now));
    }

    [Fact]
    public void ASuppliedCostOnlyFillsIncomingLinesWithoutOne()
    {
        var item = Item();
        var product = Guid.CreateVersion7();
        var other = Guid.CreateVersion7();
        item.AddLine(Guid.CreateVersion7(), product, "SKU | Product", "each", 5, null, null);
        item.AddLine(Guid.CreateVersion7(), product, "SKU | Product", "each", -2, null, null);
        item.AddLine(Guid.CreateVersion7(), other, "OTH | Other", "each", 3, 7m, null);

        Assert.False(item.SupplyUnitCost(other, 9m, "accountant", Now));
        Assert.True(item.SupplyUnitCost(product, 4.25m, "accountant", Now));
        var lines = item.Lines.ToArray();
        Assert.Equal(4.25m, lines[0].EffectiveUnitCost);
        Assert.Equal("accountant", lines[0].SuppliedBy);
        Assert.Null(lines[1].SuppliedUnitCost);
        Assert.Equal(7m, lines[2].EffectiveUnitCost);
    }

    [Fact]
    public void AWriteDownNeedsASecondPerson()
    {
        var row = new StockWriteDown(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "SKU | Product",
            100m, new DateOnly(2026, 3, 1), "Near expiry", "maker");

        Assert.False(row.CanPost("maker"));
        Assert.Throws<InvalidOperationException>(() => row.MarkPosted(Guid.CreateVersion7(), "maker", Now));
        row.MarkPosted(Guid.CreateVersion7(), "checker", Now);
        Assert.Equal(WriteDownStatus.Posted, row.Status);
        Assert.False(row.Discard("maker", Now));
    }

    private static StockPostingItem Item()
    {
        return new StockPostingItem(Guid.CreateVersion7(), "StockAdjustment", Guid.CreateVersion7().ToString("D"), "ADJ-1", "Expiry",
            null, null, null, new DateOnly(2026, 3, 1), Now, "system");
    }
}
