using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Receivables.Enums;

namespace LP.Tests.Unit.Domain.Accounting;

public sealed class ReceivablesTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Book = Guid.CreateVersion7();
    private static readonly DateOnly Date = new(2026, 3, 10);

    [Theory]
    [InlineData(1_000, 400, 600, true)]
    [InlineData(1_000, 400, 601, false)]
    [InlineData(1_000, -200, 1_200, true)]
    [InlineData(1_000, 1_500, 1, false)]
    [InlineData(0, 0, 1, false)]
    [InlineData(null, 900_000, 900_000, true)]
    public void ACustomerTakesNewCreditUpToTheLimit(int? limit, int balance, int amount, bool allowed)
    {
        Assert.Equal(allowed, Account(limit).CreditError(balance, amount) is null);
    }

    [Fact]
    public void AnInactiveCustomerTakesNoCreditAndKeepsItsCodeKindAndAccount()
    {
        var customer = Account(null);
        var account = customer.ReceivablesAccountId;
        customer.Update(" Renamed ", "", 14, 500m, false, "clerk", Now);

        Assert.Equal(("CUS-1", CustomerKind.Credit, "Renamed", null, account),
            (customer.Code, customer.Kind, customer.Name, customer.KraPin, customer.ReceivablesAccountId));

        Assert.Contains("inactive", customer.CreditError(0m, 1m), StringComparison.Ordinal);
    }

    [Fact]
    public void ARefundAndOnlyARefundPointsAtTheMoneyItGivesBack()
    {
        Assert.Throws<ArgumentException>(() => Receipt(CustomerReceiptKind.Refund, null));
        Assert.Throws<ArgumentException>(() => Receipt(CustomerReceiptKind.Receipt, Guid.CreateVersion7()));
        Assert.Equal(CustomerReceiptKind.Refund, Receipt(CustomerReceiptKind.Refund, Guid.CreateVersion7()).Kind);
    }

    [Fact]
    public void OnlySomeoneElsePostsAReceiptAndAPostedOneIsFinal()
    {
        var receipt = Receipt(CustomerReceiptKind.Receipt, null);
        Assert.False(receipt.CanPost("clerk"));
        Assert.Throws<InvalidOperationException>(() => receipt.MarkPosted(Guid.CreateVersion7(), "clerk", Now));

        receipt.MarkPosted(Guid.CreateVersion7(), "approver", Now);
        Assert.Equal((ReceivablesStatus.Posted, "approver"), (receipt.Status, receipt.PostedBy));
        Assert.False(receipt.Discard("clerk", Now));
    }

    [Fact]
    public void ACreditNoteAndOnlyACreditNotePointsAtItsInvoice()
    {
        Assert.Throws<ArgumentException>(() => Document(CustomerDocumentKind.CreditNote, null, Date));
        Assert.Throws<ArgumentException>(() => Document(CustomerDocumentKind.Invoice, Guid.CreateVersion7(), Date));
        Assert.Equal(Date, Document(CustomerDocumentKind.Invoice, null, Date.AddDays(-3)).DueDate);
    }

    [Fact]
    public void ARefusedOccurrenceCanPostLaterAndAPostedOneIsFinal()
    {
        var posting = new SourcePosting(Guid.CreateVersion7(), JournalSources.Sale, " S-1 ", " ", "S-1", Date, Now, 100m, "{}", "till");
        Assert.Equal(("S-1", null), (posting.SourceKey, posting.OriginalKey));

        posting.MarkFailed(new string('x', 400), "till", Now);
        Assert.Equal((SourcePostingStatus.Failed, SourcePosting.ReasonLength, true), (posting.Status, posting.StatusReason!.Length, posting.IsOpen));
        posting.MarkPosted(null, "worker", Now);
        Assert.Equal((SourcePostingStatus.Posted, null, 2), (posting.Status, posting.StatusReason, posting.Attempts));
        Assert.Throws<InvalidOperationException>(() => posting.MarkFailed("late", "worker", Now));
    }

    [Theory]
    [InlineData(JournalSources.Sale)]
    [InlineData(JournalSources.SaleReturn)]
    [InlineData(JournalSources.SaleCost)]
    [InlineData(JournalSources.SaleReturnCost)]
    [InlineData(JournalSources.ProviderSettlement)]
    [InlineData(JournalSources.CustomerReceipt)]
    [InlineData(JournalSources.CustomerDeposit)]
    [InlineData(JournalSources.CustomerDepositUsed)]
    [InlineData(JournalSources.CustomerRefund)]
    public void ReceivablesJournalsBelongToTheLedger(string kind)
    {
        Assert.True(JournalSources.IsLedgerOwned(kind));
    }

    private static Customer Account(decimal? limit)
    {
        return new Customer(Book, " cus-1 ", CustomerKind.Credit, "Synthetic clinic", null, 30, limit, Guid.CreateVersion7(), "clerk");
    }

    private static CustomerReceipt Receipt(CustomerReceiptKind kind, Guid? refundOf)
    {
        return new CustomerReceipt(Book, Guid.CreateVersion7(), kind, Guid.CreateVersion7(), null, Guid.CreateVersion7(), Date, "EFT-1", 500m, refundOf, "clerk");
    }

    private static CustomerDocument Document(CustomerDocumentKind kind, Guid? original, DateOnly due)
    {
        return new CustomerDocument(Book, Guid.CreateVersion7(), kind, "S-1", "S-1", Date, due, Date, 100m, original, Guid.CreateVersion7(), "till");
    }
}
