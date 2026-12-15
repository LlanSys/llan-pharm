using LP.Domain.Features.Accounting.Payables;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Tests.Unit.Domain.Accounting;

public sealed class PayablesTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Book = Guid.CreateVersion7();
    private static readonly DateOnly Date = new(2026, 3, 10);

    [Theory]
    [InlineData("P051234567X", true)]
    [InlineData("A000000001Z", true)]
    [InlineData("p051234567x", false)]
    [InlineData("P05123456X", false)]
    [InlineData("051234567XX", false)]
    [InlineData("P0512345678", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void AKraPinIsALetterNineDigitsAndALetter(string? pin, bool valid)
    {
        Assert.Equal(valid, PayablesRules.IsKraPin(pin));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(30, 1)]
    [InlineData(31, 2)]
    [InlineData(60, 2)]
    [InlineData(61, 3)]
    [InlineData(90, 3)]
    [InlineData(91, 4)]
    public void OpenAmountsAgeByDaysPastTheirDueDate(int daysOverdue, int bucket)
    {
        var due = new DateOnly(2026, 3, 31);
        Assert.Equal(bucket, PayablesRules.AgeingBucket(due, due.AddDays(daysOverdue)));
    }

    [Fact]
    public void ADocumentTotalsItsLinesAndKeepsUnclaimableTaxInTheCost()
    {
        var invoice = Invoice();
        invoice.AddLine(Guid.CreateVersion7(), null, "Electricity", Tax(10_000m, 1_600m, recoverable: true));
        invoice.AddLine(Guid.CreateVersion7(), null, "Taxi", Tax(100m, 16m, recoverable: false));

        Assert.Equal((10_100m, 1_616m, 1_600m, 11_716m), (invoice.NetAmount, invoice.TaxAmount, invoice.RecoverableTax, invoice.Total));
        Assert.Equal([10_000m, 116m], invoice.Lines.Select(line => line.Cost));
        Assert.Equal([1, 2], invoice.Lines.Select(line => line.LineNumber));
    }

    [Fact]
    public void SupplierLinesCarryInputTaxOnly()
    {
        var invoice = Invoice();
        Assert.Throws<ArgumentException>(() => invoice.AddLine(Guid.CreateVersion7(), null, "Sale", Tax(100m, 16m, true) with
        {
            Direction = TaxDirection.Output
        }));
    }

    [Fact]
    public void OnlySomeoneElsePostsADraftAndPostedOrDiscardedDocumentsDoNotChange()
    {
        var invoice = Invoice();
        invoice.AddLine(Guid.CreateVersion7(), null, "Rent", Tax(1_000m, 160m, true));

        Assert.False(invoice.CanPost("clerk"));
        Assert.Throws<InvalidOperationException>(() => invoice.MarkPosted(Guid.CreateVersion7(), "clerk", Now));
        invoice.MarkPosted(Guid.CreateVersion7(), "approver", Now);
        Assert.Equal((PayablesStatus.Posted, "approver"), (invoice.Status, invoice.PostedBy));
        Assert.False(invoice.Discard("clerk", Now));
        Assert.Throws<InvalidOperationException>(() => invoice.AddLine(Guid.CreateVersion7(), null, "Late line", Tax(1m, 0m, true)));

        var payment = new SupplierPayment(Book, Guid.CreateVersion7(), Guid.CreateVersion7(), null, Date, "EFT-1", 500m, "clerk");
        Assert.True(payment.Discard("clerk", Now));
        Assert.False(payment.CanPost("approver"));
    }

    [Fact]
    public void ACreditNoteAndOnlyACreditNotePointsAtItsInvoice()
    {
        Assert.Throws<ArgumentException>(() => new SupplierDocument(Book, Guid.CreateVersion7(), SupplierDocumentKind.CreditNote, "CN-1", null, Date,
            Date, "No original", null, "clerk"));
        Assert.Throws<ArgumentException>(() => new SupplierDocument(Book, Guid.CreateVersion7(), SupplierDocumentKind.Invoice, "INV-1", null, Date,
            Date, "Has an original", Guid.CreateVersion7(), "clerk"));
        var note = new SupplierDocument(Book, Guid.CreateVersion7(), SupplierDocumentKind.CreditNote, " CN-1 ", null, Date, Date.AddDays(-3),
            "Overcharge", Guid.CreateVersion7(), "clerk");
        Assert.Equal(("CN-1", Date), (note.SupplierReference, note.DueDate));
    }

    [Fact]
    public void AnAllocationIsAPositiveAmount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SupplierAllocation(Book, Guid.CreateVersion7(), Guid.CreateVersion7(),
            AllocationSource.Payment, Guid.CreateVersion7(), 0m, Date, "clerk"));
    }

    [Fact]
    public void ASupplierKeepsItsCodeAndPayablesAccountAndNormalisesItsPin()
    {
        var payables = Guid.CreateVersion7();
        var supplier = new Supplier(Book, " sup-1 ", " Synthetic Supplies ", " p051234567x ", 30, null, payables, "clerk");
        Assert.Equal(("SUP-1", "Synthetic Supplies", "P051234567X"), (supplier.Code, supplier.Name, supplier.KraPin));

        supplier.Update("Renamed", "", 14, null, false, "clerk", Now);
        Assert.Equal(("SUP-1", "Renamed", null, 14, false, payables),
            (supplier.Code, supplier.Name, supplier.KraPin, supplier.PaymentTermsDays, supplier.IsActive, supplier.PayablesAccountId));
    }

    private static SupplierDocument Invoice()
    {
        return new SupplierDocument(Book, Guid.CreateVersion7(), SupplierDocumentKind.Invoice, "INV-1", "ETIMS-1", Date, Date.AddDays(30),
            "Synthetic expense", null, "clerk");
    }

    private static TaxSnapshot Tax(decimal net, decimal tax, bool recoverable)
    {
        return new TaxSnapshot(Guid.CreateVersion7(), "VAT16", TaxDirection.Input, 16m, TaxRounding.HalfUp, net, tax, recoverable, null);
    }
}
