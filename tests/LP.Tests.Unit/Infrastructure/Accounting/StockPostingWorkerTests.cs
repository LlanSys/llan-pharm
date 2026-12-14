using LP.Infrastructure.Features.Accounting.Stock;

namespace LP.Tests.Unit.Infrastructure.Accounting;

public sealed class StockPostingWorkerTests
{
    [Theory]
    [InlineData("Accounting")]
    [InlineData("accounting")]
    [InlineData("ACCOUNTING")]
    public void AccountingAssignmentEnablesStockPostingWhateverItsCase(string assignedKey)
        => Assert.True(StockPostingWorker.AccountingEnabled(["Core", "IAM", assignedKey]));

    [Fact]
    public void TenantsWithoutAccountingAreSkipped()
        => Assert.False(StockPostingWorker.AccountingEnabled(["Core", "IAM", "Payments"]));
}
