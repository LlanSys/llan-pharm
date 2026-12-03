using LP.Domain.Features.Operations.StockFoundation.Entities;

namespace LP.Tests.Unit.Domain.Operations;

public sealed class StockInvariantTests
{
    [Fact]
    public void BalanceRefusesUnderflowAndOverflowWithoutChangingItsQuantity()
    {
        var row = new StockBalance(Guid.CreateVersion7(), Guid.CreateVersion7(), "actor");
        Assert.False(row.Apply(-1));
        Assert.True(row.Apply(long.MaxValue));
        Assert.False(row.Apply(1));
        Assert.Equal(long.MaxValue, row.Quantity);
        Assert.False(row.Apply(long.MinValue));
        Assert.True(row.Apply(-long.MaxValue));
        Assert.Equal(0, row.Quantity);
    }

    [Fact]
    public void PackConversionIsExactAndCannotOverflow()
    {
        var pack = new ProductPack(Guid.CreateVersion7(), "Hundred", 100, "tablet", "BAR", "actor");
        Assert.True(pack.TryConvert(2, out var result));
        Assert.Equal(200, result);
        Assert.False(pack.TryConvert(long.MaxValue, out _));
        Assert.False(pack.TryConvert(0, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductPack(Guid.CreateVersion7(), "Bad", 0, "tablet", null, "actor"));
    }

    [Fact]
    public void PartialCustodyCannotBeReceivedTwiceOrOverReceived()
    {
        var line = new StockTransferLine(Guid.CreateVersion7(), Guid.CreateVersion7(), 100, "Snapshot", "tablet", "actor");
        Assert.True(line.Receive(40));
        Assert.False(line.Receive(61));
        Assert.Equal(40, line.Received);
        Assert.True(line.Receive(60));
        Assert.False(line.Receive(1));
        Assert.False(line.Receive(0));
        Assert.Equal(line.Quantity, line.Received);
    }

    [Fact]
    public void TransferApprovalAndCancellationFenceIssue()
    {
        var row = new StockTransfer(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "REF", "{}", "creator");
        row.Lines.Add(new StockTransferLine(row.Id, Guid.CreateVersion7(), 1, "Snapshot", "each", "creator"));
        Assert.False(row.Issue(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch));
        Assert.False(row.Approve("creator", "self", DateTimeOffset.UnixEpoch));
        Assert.True(row.Approve("reviewer", "evidence", DateTimeOffset.UnixEpoch));
        Assert.True(row.Cancel("creator", "Changed plan", DateTimeOffset.UnixEpoch));
        Assert.False(row.Issue(Guid.CreateVersion7(), DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void PostedDocumentsCannotBeReapprovedOrCancelled()
    {
        var row = new StockDocument(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Receipt", "REF", "Source", "{}", "creator");
        row.Lines.Add(new StockDocumentLine(row.Id, Guid.CreateVersion7(), 1, null, 1, 1, 0m, "Snapshot", "each", "creator"));
        Assert.False(row.CanPost("creator", "self"));
        row.MarkPosted("reviewer", "evidence", DateTimeOffset.UnixEpoch);
        Assert.False(row.CanPost("another-reviewer", "changed"));
        Assert.False(row.Cancel("creator", "erase", DateTimeOffset.UnixEpoch));
        Assert.Equal("reviewer", row.PostedBy);
    }

    [Fact]
    public void PositiveQuantityDoesNotOverrideRestrictionOrExpiry()
    {
        var today = new DateOnly(2030, 1, 1);
        var row = new StockBatch(Guid.CreateVersion7(), Guid.CreateVersion7(), "LOT", today.AddDays(1), "creator");
        Assert.True(row.IsEligible(today));
        Assert.False(row.IsEligible(today.AddDays(1)));
        row.Restrict(true, "Recall", "reviewer", DateTimeOffset.UnixEpoch);
        Assert.False(row.IsEligible(today));
    }
}
