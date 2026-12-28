using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Tests.Unit.Domain.Accounting;

public sealed class TaxTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Book = Guid.CreateVersion7();

    [Theory]
    [InlineData(100.00, 16, TaxRounding.HalfUp, 16.00)]
    [InlineData(0.03, 16, TaxRounding.HalfUp, 0.00)]
    [InlineData(10.03125, 16, TaxRounding.HalfUp, 1.61)]
    [InlineData(0.15625, 16, TaxRounding.HalfUp, 0.03)]
    [InlineData(0.15625, 16, TaxRounding.HalfEven, 0.02)]
    [InlineData(999.99, 0, TaxRounding.HalfUp, 0.00)]
    public void TaxIsTheRateRoundedToTwoDecimalsByTheCodesRule(decimal taxable, decimal rate, TaxRounding rounding, decimal expected)
    {
        Assert.Equal(expected, TaxRate.Compute(taxable, rate, rounding));
    }

    [Theory]
    [InlineData(70.00, 16, TaxRounding.HalfUp, 9.66)]
    [InlineData(116.00, 16, TaxRounding.HalfUp, 16.00)]
    [InlineData(0.01, 16, TaxRounding.HalfUp, 0.00)]
    [InlineData(0.05, 25, TaxRounding.HalfUp, 0.01)]
    [InlineData(1.025, 25, TaxRounding.HalfUp, 0.21)]
    [InlineData(1.025, 25, TaxRounding.HalfEven, 0.20)]
    [InlineData(70.00, 0, TaxRounding.HalfUp, 0.00)]
    public void TaxInsideAPriceIsTakenOutByTheCodesRule(decimal price, decimal rate, TaxRounding rounding, decimal expected)
    {
        Assert.Equal(expected, TaxRate.ComputeInclusive(price, rate, rounding));
    }

    [Theory]
    [InlineData(TaxRounding.HalfUp)]
    [InlineData(TaxRounding.HalfEven)]
    public void EveryPriceSplitsIntoNetAndTaxThatTheLedgerAccepts(TaxRounding rounding)
    {
        var rate = new TaxRate(Book, Guid.CreateVersion7(), new DateOnly(2021, 1, 1), 16m, rounding, "tax-owner");
        var failures = 0;

        for (var cents = 1; cents <= 1_000_000; cents++)
        {
            var price = cents / 100m;
            var tax = TaxRate.ComputeInclusive(price, 16m, rounding);
            var net = price - tax;

            if (net < 0 || decimal.Round(net, 2) != net || !rate.Matches(net, tax, true))
            {
                failures++;
            }
        }

        Assert.Equal(0, failures);
    }

    [Fact]
    public void ATaxInclusiveLineIsCheckedOnlyByTheTaxInclusiveRule()
    {
        var rate = new TaxRate(Book, Guid.CreateVersion7(), new DateOnly(2021, 1, 1), 16m, TaxRounding.HalfUp, "tax-owner");

        Assert.True(rate.Matches(60.34m, 9.66m, true));
        Assert.False(rate.Matches(60.34m, 9.66m, false));
        Assert.True(rate.Matches(60.34m, 9.65m, false));
        Assert.False(rate.Matches(60.33m, 9.67m, true));
    }

    [Fact]
    public void TheRateInForceIsTheLatestThatHasStarted()
    {
        var code = Guid.CreateVersion7();
        TaxRate[] rates =
        [
            new(Book, code, new DateOnly(2020, 4, 1), 14m, TaxRounding.HalfUp, "tax-owner"),
            new(Book, code, new DateOnly(2021, 1, 1), 16m, TaxRounding.HalfUp, "tax-owner")
        ];

        Assert.Null(TaxRate.InForce(rates, new DateOnly(2020, 3, 31)));
        Assert.Equal(14m, TaxRate.InForce(rates, new DateOnly(2020, 12, 31))!.RatePercent);
        Assert.Equal(16m, TaxRate.InForce(rates, new DateOnly(2021, 1, 1))!.RatePercent);
        Assert.Equal(16m, TaxRate.InForce(rates, new DateOnly(2026, 6, 30))!.RatePercent);
    }

    [Fact]
    public void RatesMustFitTheTreatment()
    {
        var standard = new TaxCode(Book, "vat16", "Standard", TaxTreatment.Standard, true, "b", "tax-owner");
        var exempt = new TaxCode(Book, "EXEMPT", "Exempt", TaxTreatment.Exempt, false, null, "tax-owner");

        Assert.Equal("VAT16", standard.Code);
        Assert.Equal("B", standard.KraTaxType);
        Assert.True(standard.AcceptsRate(16m));
        Assert.False(standard.AcceptsRate(0m));
        Assert.True(exempt.AcceptsRate(0m));
        Assert.False(exempt.AcceptsRate(16m));
        Assert.False(TaxRate.IsValidRate(16.00001m));
        Assert.False(TaxRate.IsValidRate(101m));
    }

    [Fact]
    public void AChangedKraMappingNeedsConfirmingAgain()
    {
        var code = new TaxCode(Book, "VAT16", "Standard", TaxTreatment.Standard, true, null, "tax-owner");
        Assert.False(code.ConfirmKraMapping("tax-owner", Now));

        code.Update("Standard", true, true, "B", "tax-owner", Now);
        Assert.True(code.ConfirmKraMapping("tax-owner", Now));
        Assert.True(code.IsKraConfirmed);

        code.Update("Standard rate", true, true, "B", "tax-owner", Now);
        Assert.True(code.IsKraConfirmed);

        code.Update("Standard rate", true, true, "E", "tax-owner", Now);
        Assert.False(code.IsKraConfirmed);
        Assert.Null(code.KraConfirmedBy);
    }

    [Fact]
    public void AProductTakesTheClassificationInForceOnTheDate()
    {
        var product = Guid.CreateVersion7();
        var exempt = Guid.CreateVersion7();
        var standard = Guid.CreateVersion7();
        var none = new EtimsItemFields(null, null, null, null, null);
        ProductTaxClass[] rows =
        [
            new(Book, product, "SKU-1 Tablets", exempt, new DateOnly(2026, 1, 1), new EtimsItemFields(" 1234 ", "2", "bx", "u", "ke"), "tax-owner"),
            new(Book, product, "SKU-1 Tablets", standard, new DateOnly(2026, 7, 1), none, "tax-owner")
        ];

        Assert.Null(ProductTaxClass.InForce(rows, new DateOnly(2025, 12, 31)));
        Assert.Equal(exempt, ProductTaxClass.InForce(rows, new DateOnly(2026, 6, 30))!.TaxCodeId);
        Assert.Equal(standard, ProductTaxClass.InForce(rows, new DateOnly(2026, 7, 1))!.TaxCodeId);
        Assert.Equal(new EtimsItemFields("1234", "2", "BX", "U", "KE"), rows[0].Item);
    }

    [Theory]
    [InlineData(TaxDirection.Output, 0, 100, 1)]
    [InlineData(TaxDirection.Output, 100, 0, -1)]
    [InlineData(TaxDirection.Input, 100, 0, 1)]
    [InlineData(TaxDirection.Input, 0, 100, -1)]
    public void TheLineSideGivesTheTaxSign(TaxDirection direction, decimal debit, decimal credit, int expected)
    {
        // A sale credits income (+output); a credit note debits it (-output). A purchase debits cost (+input).
        Assert.Equal(expected, TaxSnapshot.Sign(direction, debit, credit));
    }

    [Fact]
    public void AJournalLineKeepsItsTaxSnapshotAndAReversalCopiesIt()
    {
        var snapshot = new TaxSnapshot(Guid.CreateVersion7(), "VAT16", TaxDirection.Output, 16m, TaxRounding.HalfUp, 100m, 16m, false, null, true);
        var journal = new Journal(Book, "Manual", null, new DateOnly(2026, 3, 1), false, "Taxed", "maker");
        journal.AddLine(Guid.CreateVersion7(), null, 116m, 0m, null);
        journal.AddLine(Guid.CreateVersion7(), null, 0m, 100m, null, snapshot);
        journal.AddLine(Guid.CreateVersion7(), null, 0m, 16m, null);

        var line = journal.Lines.Single(item => item.TaxCodeId is not null);
        Assert.Equal(snapshot, line.Tax);
        Assert.Null(journal.Lines.First().Tax);

        var period = new FiscalPeriod(Book, Guid.CreateVersion7(), 2026, 3, new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), "controller");
        journal.Post(1, period, new DateOnly(2026, 3, 1), false, "checker", Now);
        var reversed = journal.CreateReversal(new DateOnly(2026, 3, 2), "Undo", "maker").Lines.Single(item => item.TaxCodeId is not null);

        Assert.Equal(snapshot, reversed.Tax);
        Assert.Equal((100m, 0m), (reversed.Debit, reversed.Credit));
    }

    [Theory]
    [InlineData(1000, 400, 1000, 400, 600)]
    [InlineData(300, 500, 300, 500, 0)]
    [InlineData(0, 250, 0, 250, 0)]
    [InlineData(-50, 0, 0, 0, 0)]
    public void ASettlementClearsBothControlAccountsIntoVatPayable(decimal output, decimal input, decimal outputDebit, decimal inputCredit,
        decimal payableCredit)
    {
        var lines = VatSettlement.Lines(output, input);
        var debits = lines.Sum(line => line.Debit);
        var credits = lines.Sum(line => line.Credit);

        Assert.Equal(debits, credits);
        Assert.All(lines, line => Assert.True((line.Debit > 0) != (line.Credit > 0)));
        Assert.Equal(outputDebit, lines.Where(line => line.Side == VatSettlementSide.Output).Sum(line => line.Debit));
        Assert.Equal(inputCredit, lines.Where(line => line.Side == VatSettlementSide.Input).Sum(line => line.Credit));
        Assert.Equal(payableCredit, lines.Where(line => line.Side == VatSettlementSide.Payable).Sum(line => line.Credit));
    }

    [Theory]
    [InlineData(TaxDirection.Output, true, 0, 50)]
    [InlineData(TaxDirection.Output, false, 50, 0)]
    [InlineData(TaxDirection.Input, true, 50, 0)]
    [InlineData(TaxDirection.Input, false, 0, 50)]
    public void AnAdjustmentMovesTheVatBalanceItNames(TaxDirection side, bool increase, decimal vatDebit, decimal vatCredit)
    {
        var row = new VatAdjustment(Book, side, increase, 50m, Guid.CreateVersion7(), null, new DateOnly(2026, 3, 31), "Apportionment", "maker");

        Assert.Equal((vatDebit, vatCredit), row.VatLine);
        Assert.Equal((vatCredit, vatDebit), row.CounterLine);
        Assert.Equal(increase ? 50m : -50m, row.SignedAmount);
    }

    [Fact]
    public void VatDocumentsNeedASecondPerson()
    {
        var settlement = new VatSettlement(Book, Guid.CreateVersion7(), 2026, 3, new DateOnly(2026, 3, 31), 100m, 40m, "maker");

        Assert.Equal(60m, settlement.NetPayable);
        Assert.False(settlement.CanPost("maker"));
        Assert.Throws<InvalidOperationException>(() => settlement.MarkPosted(Guid.CreateVersion7(), "maker", Now));
        settlement.MarkPosted(Guid.CreateVersion7(), "checker", Now);
        Assert.Equal(VatDocumentStatus.Posted, settlement.Status);
        Assert.False(settlement.Discard("maker", Now));
    }
}
