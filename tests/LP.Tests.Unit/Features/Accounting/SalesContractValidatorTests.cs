using LP.Application.Features.Accounting.Ledger;
using LP.Application.Features.Accounting.Posting;

namespace LP.Tests.Unit.Features.Accounting;

public sealed class SalesContractValidatorTests
{
    private static readonly Guid Branch = Guid.CreateVersion7();
    private static readonly Guid Customer = Guid.CreateVersion7();
    private static readonly SaleLine Line = new("Synthetic item", true, 1_000m, Guid.CreateVersion7(), 16m, 160m);

    private static readonly SalePosting Sale = new(Guid.CreateVersion7(), Branch, "S-1", "S-1", new DateOnly(2026, 3, 1), DateTimeOffset.UnixEpoch, [Line],
        [new SaleTender(SaleTenderMethod.Cash, 160m)], [new SaleCharge(Customer, 1_000m)]);

    private static readonly SettlementPosting Settlement = new(Guid.CreateVersion7(), "P-1", "P-1", SettlementProvider.Card, Guid.CreateVersion7(),
        new DateOnly(2026, 3, 2), DateTimeOffset.UnixEpoch, 985m, [new SettlementLine(Branch, 1_000m, 15m)]);

    [Fact]
    public void ABalancedSaleIsAccepted()
    {
        Assert.True(IsValid(Sale));
        Assert.True(IsValid(Sale with
        {
            SaleKey = "R-1",
            ReturnOfSaleKey = "S-1"
        }));
    }

    [Fact]
    public void ASaleThatDoesNotAddUpIsRefused()
    {
        SalePosting[] broken =
        [
            Sale with { Tenders = [] },
            Sale with { Tenders = [new SaleTender(SaleTenderMethod.Cash, 161m)] },
            Sale with { Charges = [new SaleCharge(Customer, 500m), new SaleCharge(Customer, 500m)] },
            Sale with { Lines = [Line with { StockQuantity = 1 }] },
            Sale with { Lines = [Line with { StockQuantity = -1, ProductId = Guid.CreateVersion7(), BaseUnit = "each" }] },
            Sale with { Lines = [Line with { NetAmount = 1_000.004m, TaxAmount = 159.996m }] },
            Sale with { Lines = [Line, Line with { NetAmount = -100m, TaxAmount = 100m }] },
            Sale with { Lines = [] },
            Sale with { ReturnOfSaleKey = "S-1" },
            Sale with { ReturnOfSaleKey = " " },
            Sale with { Reference = new string('9', 61) }
        ];

        Assert.All(broken, sale => Assert.False(IsValid(sale)));
    }

    [Fact]
    public void ASettlementStatesItsFeesApartFromMissingMoney()
    {
        var validator = new SubmitSettlementValidator();
        Assert.True(validator.Validate(new SubmitSettlementCommand(Settlement)).IsValid);
        Assert.False(validator.Validate(new SubmitSettlementCommand(Settlement with
        {
            NetAmount = 980m
        })).IsValid);

        Assert.False(validator.Validate(new SubmitSettlementCommand(Settlement with
        {
            Lines = []
        })).IsValid);

        Assert.False(validator.Validate(new SubmitSettlementCommand(Settlement with
        {
            NetAmount = 989m,
            Lines = [new SettlementLine(Branch, 1_000m, 10m), new SettlementLine(Branch, 10m, 11m)]
        })).IsValid);
    }

    [Theory]
    [InlineData(PostingRoles.TradeReceivables)]
    [InlineData(PostingRoles.SchemeReceivables)]
    [InlineData(PostingRoles.CustomerDeposits)]
    public void TheGeneralContractCannotTouchCustomerAccounts(string role)
    {
        var request = new PostingRequest(Guid.CreateVersion7(), "SyntheticSource", "K-1", new DateOnly(2026, 3, 1), "Synthetic",
            [new PostingLine(role, null, 10m, 0m), new PostingLine(PostingRoles.BankCharges, Branch, 0m, 10m)]);

        Assert.False(new SubmitPostingValidator().Validate(new SubmitPostingCommand(request)).IsValid);
        Assert.True(new SubmitPostingValidator().Validate(new SubmitPostingCommand(request with
        {
            Lines = [request.Lines[0] with { Role = PostingRoles.CashOnHand, BranchId = Branch }, request.Lines[1]]
        })).IsValid);
    }

    private static bool IsValid(SalePosting sale)
    {
        return new SubmitSaleValidator().Validate(new SubmitSaleCommand(sale)).IsValid;
    }
}
