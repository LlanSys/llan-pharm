using LP.Application.Features.Accounting.Assets;
using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;

namespace LP.Tests.Unit.Features.Accounting;

public sealed class FixedAssetTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 10, 8, 0, 0, TimeSpan.Zero);
    private static readonly AssetDetails Details = new("Shelving", null, null, new DateOnly(2026, 1, 20), new DateOnly(2026, 1, 25), 1_100m, 100m, 3, 0m, null);

    [Fact]
    public void RoundedMonthsAddUpToExactlyTheAmount()
    {
        var first = new DateOnly(2026, 11, 1);
        Assert.Equal(0m, StraightLine.ChargedTo(100m, 3, first, new DateOnly(2026, 10, 1)));
        Assert.Equal(33.33m, StraightLine.ChargedTo(100m, 3, first, first));
        Assert.Equal(66.67m, StraightLine.ChargedTo(100m, 3, first, new DateOnly(2026, 12, 1)));
        Assert.Equal(100m, StraightLine.ChargedTo(100m, 3, first, new DateOnly(2027, 1, 1)));
        Assert.Equal(100m, StraightLine.ChargedTo(100m, 3, first, new DateOnly(2030, 1, 1)));
        Assert.Equal(new DateOnly(2028, 2, 29), StraightLine.MonthEnd(new DateOnly(2028, 2, 3)));
    }

    [Fact]
    public void AMissedMonthIsCaughtUpAndNothingPassesTheResidualValue()
    {
        var asset = Active(Details);
        Assert.Equal(333.33m, asset.DueFor(new DateOnly(2026, 1, 1)));
        Assert.Equal(666.67m, asset.DueFor(new DateOnly(2026, 2, 1)));
        asset.Charge(new DateOnly(2026, 2, 1), 666.67m, "worker", Now);
        Assert.Equal(0m, asset.DueFor(new DateOnly(2026, 1, 1)));
        Assert.Throws<InvalidOperationException>(() => asset.Charge(new DateOnly(2026, 3, 1), 1m, "worker", Now));
        asset.Charge(new DateOnly(2026, 3, 1), 333.33m, "worker", Now);
        Assert.Equal(0m, asset.DueFor(new DateOnly(2030, 1, 1)));
        Assert.Equal(100m, asset.CarryingAmount);
    }

    [Fact]
    public void DepreciationBroughtForwardLeavesTheRestForTheRemainingMonths()
    {
        var asset = Active(Details with
        {
            AcquisitionDate = new DateOnly(2025, 1, 5),
            InServiceDate = new DateOnly(2025, 1, 5),
            UsefulLifeMonths = 24,
            OpeningDepreciation = 400m,
            OpeningThrough = new DateOnly(2025, 12, 31)
        });

        Assert.Equal(new DateOnly(2026, 1, 1), asset.FirstMonth);
        Assert.Equal(400m, asset.DepreciationTo(new DateOnly(2025, 6, 1)));
        Assert.Equal(50m, asset.DueFor(new DateOnly(2026, 1, 1)));
        Assert.Equal(600m, asset.DueFor(new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public void TheMonthOfDisposalIsNotCharged()
    {
        var asset = Active(Details);
        Assert.Equal(0m, asset.DisposalAdjustment(new DateOnly(2026, 1, 31)));
        Assert.Equal(666.67m, asset.DisposalAdjustment(new DateOnly(2026, 3, 1)));
        asset.Charge(new DateOnly(2026, 2, 1), 666.67m, "worker", Now);
        Assert.Equal(-333.34m, asset.DisposalAdjustment(new DateOnly(2026, 2, 15)));
        Assert.Contains("2026-02-01", asset.DisposalProblem(new DateOnly(2026, 1, 31)), StringComparison.Ordinal);
        asset.MarkDisposed(new DateOnly(2026, 2, 15), -333.34m, "poster", Now);
        Assert.Equal(766.67m, asset.CarryingAmount);
        Assert.NotNull(asset.DisposalProblem(new DateOnly(2026, 3, 1)));
        Assert.Equal(0m, asset.DueFor(new DateOnly(2026, 3, 1)));
    }

    [Fact]
    public void ImpossibleFiguresAreExplained()
    {
        Assert.Null(FixedAsset.Problem(Details));
        Assert.Contains("cost", FixedAsset.Problem(Details with { Cost = 0m }), StringComparison.Ordinal);
        Assert.Contains("residual", FixedAsset.Problem(Details with { ResidualValue = 1_200m }), StringComparison.Ordinal);
        Assert.Contains("before it was acquired", FixedAsset.Problem(Details with { InServiceDate = new DateOnly(2026, 1, 1) }), StringComparison.Ordinal);
        Assert.Contains("month end", FixedAsset.Problem(Details with { OpeningDepreciation = 10m }), StringComparison.Ordinal);
        Assert.Contains("month end", FixedAsset.Problem(Details with { OpeningThrough = new DateOnly(2026, 2, 27) }), StringComparison.Ordinal);
        var ended = Details with { OpeningDepreciation = 10m, OpeningThrough = new DateOnly(2026, 3, 31) };
        Assert.Contains("useful life ended", FixedAsset.Problem(ended), StringComparison.Ordinal);
        Assert.Null(FixedAsset.Problem(ended with { OpeningDepreciation = 1_000m }));
    }

    [Fact]
    public void OnePersonCannotPrepareAndApprove()
    {
        var category = Category();
        var asset = new FixedAsset(category.BookId, category, Guid.CreateVersion7(), " fit-1 ", Details, "clerk");
        Assert.Equal("FIT-1", asset.Code);
        Assert.Throws<InvalidOperationException>(() => asset.Approve("clerk", Now));
        Assert.Equal(0m, asset.DueFor(new DateOnly(2026, 5, 1)));
        Assert.True(asset.Discard("clerk", Now));
        Assert.False(asset.CanApprove("poster"));

        var date = new DateOnly(2026, 2, 1);
        var disposal = new AssetDisposal(category.BookId, asset.Id, AssetDisposalKind.WriteOff, date, "Lost", null, "clerk");
        Assert.Throws<InvalidOperationException>(() => disposal.MarkPosted(Guid.CreateVersion7(), 0m, 10m, 0m, "clerk", Now));
        disposal.MarkPosted(Guid.CreateVersion7(), 0m, 10m, 0m, "poster", Now);
        Assert.Equal(-10m, disposal.GainOrLoss);
        Assert.Throws<ArgumentException>(() => new AssetDisposal(category.BookId, asset.Id, AssetDisposalKind.Sale, date, "Sold", null, "clerk"));
    }

    [Fact]
    public void AssetRolesAreMappableAndAssetJournalsBelongToTheLedger()
    {
        Assert.Contains(PostingRoles.Depreciation, PostingRoles.All);
        Assert.Contains(PostingRoles.AccumulatedDepreciation, PostingRoles.All);
        Assert.Contains(PostingRoles.AssetDisposal, PostingRoles.All);
        Assert.True(JournalSources.IsLedgerOwned(JournalSources.Depreciation));
        Assert.True(JournalSources.IsLedgerOwned(JournalSources.AssetDisposal));
        Assert.True(JournalSources.IsLedgerOwned(JournalSources.AssetCorrection));
    }

    [Fact]
    public void OnlyASaleHasAPriceAndAMoneyAccount()
    {
        var writeOff = new CreateAssetDisposalRequest(Guid.CreateVersion7(), "WriteOff", new DateOnly(2026, 2, 1), "Lost", 0m, null, null, null, null);
        var sale = writeOff with { Kind = "Sale", Proceeds = 5m, MoneyAccountId = Guid.CreateVersion7() };
        Assert.True(IsValid(writeOff));
        Assert.True(IsValid(sale));
        Assert.False(IsValid(writeOff with { Proceeds = 5m }));
        Assert.False(IsValid(sale with { Proceeds = 0m }));
        Assert.False(IsValid(sale with { MoneyAccountId = null }));
        Assert.False(IsValid(writeOff with { Kind = "2" }));
    }

    private static bool IsValid(CreateAssetDisposalRequest request)
    {
        return new CreateAssetDisposalValidator().Validate(new CreateAssetDisposalCommand(request)).IsValid;
    }

    private static AssetCategory Category()
    {
        return new AssetCategory(Guid.CreateVersion7(), "Fixtures", Guid.CreateVersion7(), 96, "clerk");
    }

    private static FixedAsset Active(AssetDetails details)
    {
        var category = Category();
        var asset = new FixedAsset(category.BookId, category, Guid.CreateVersion7(), "FIT-1", details, "clerk");
        asset.Approve("poster", Now);
        return asset;
    }
}
