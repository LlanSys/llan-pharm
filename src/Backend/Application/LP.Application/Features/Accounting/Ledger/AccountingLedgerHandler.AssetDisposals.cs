using LP.Application.Features.Accounting.Assets;
using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    private const int DisposalListLimit = 200;

    public async Task<AppResponse<IReadOnlyList<AssetDisposalResponse>>> Handle(GetAssetDisposalsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<AssetDisposalResponse>>("Set of books not found.");
        }

        AssetDisposalStatus? status = request.Status is null ? null : Enum.Parse<AssetDisposalStatus>(request.Status);
        var rows = await unit.AssetDisposals.ListAsync(query => query.Where(item => item.BookId == request.BookId && (status == null || item.Status == status))
            .OrderByDescending(item => item.DisposalDate).ThenByDescending(item => item.CreatedAt).Take(DisposalListLimit), ct).ConfigureAwait(false);

        var ids = rows.Select(item => item.AssetId).Distinct().ToArray();
        var assets = (await unit.FixedAssets.ListAsync(query => query.Where(item => ids.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.MoneyAccountId).OfType<Guid>(), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);
        var result = new List<AssetDisposalResponse>(rows.Count);

        foreach (var row in rows)
        {
            var asset = assets[row.AssetId];
            var (adjustment, carrying, tax, gain) = (row.DepreciationAdjustment, row.CarryingAmount, row.TaxAmount, row.GainOrLoss);

            if (row.Status == AssetDisposalStatus.Draft)
            {
                (adjustment, carrying) = Leaving(asset, row);
                tax = (await SaleTaxAsync(row, ct).ConfigureAwait(false)).Quote?.TaxAmount ?? 0m;
                gain = row.Kind == AssetDisposalKind.Correction ? 0m : row.Proceeds - carrying;
            }

            result.Add(new AssetDisposalResponse(row.Id, row.AssetId, asset.Code, asset.Name, asset.BranchId, row.Kind.ToString(), row.DisposalDate,
                row.Reason, row.Proceeds, tax, row.MoneyAccountId is { } money ? Label(accounts, money) : null, row.MoneyBranchId, row.Reference,
                adjustment, carrying, gain, row.Status.ToString(), row.CreatedBy, names[row.CreatedBy], row.CreatedAt, Name(names, row.PostedBy),
                row.PostedAt, row.JournalId));
        }

        return AppResponses.Success<IReadOnlyList<AssetDisposalResponse>>(result);
    }

    public async Task<AppResponse<Guid>> Handle(CreateAssetDisposalCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var located = await unit.FixedAssets.FirstOrDefaultAsync(item => item.Id == input.AssetId, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Asset not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var book = (await BookAsync(located.BookId, ct).ConfigureAwait(false))!;
            var asset = (await unit.FixedAssets.FindByIdAsync(input.AssetId, ct).ConfigureAwait(false))!;

            if (await unit.AssetDisposals.AnyAsync(item => item.AssetId == asset.Id && item.Status == AssetDisposalStatus.Draft, ct).ConfigureAwait(false))
            {
                return Fail("A disposal of this asset is already waiting. Post or discard it first.");
            }

            var kind = Enum.Parse<AssetDisposalKind>(input.Kind);
            var proceeds = kind == AssetDisposalKind.Sale
                ? new DisposalProceeds(input.Proceeds, input.TaxCodeId, input.MoneyAccountId!.Value, input.MoneyBranchId, input.Reference)
                : null;

            var row = new AssetDisposal(book.Id, asset.Id, kind, input.DisposalDate, input.Reason, proceeds, Actor) { TenantId = tenant.TenantId };

            if (await DisposalErrorAsync(book, asset, row, ct).ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            if ((await SaleTaxAsync(row, ct).ConfigureAwait(false)).Error is { } taxError)
            {
                return Fail(taxError);
            }

            await unit.AssetDisposals.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(PostAssetDisposalCommand request, CancellationToken ct)
    {
        var located = await unit.AssetDisposals.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Disposal not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var row = await unit.AssetDisposals.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (row is null || row.Status != AssetDisposalStatus.Draft)
            {
                return Fail("Only a draft disposal can be posted.");
            }

            if (!row.CanPost(Actor))
            {
                return Fail("A disposal must be posted by someone other than the person who prepared it.");
            }

            var book = (await BookAsync(row.BookId, ct).ConfigureAwait(false))!;
            var asset = (await unit.FixedAssets.FindByIdAsync(row.AssetId, ct).ConfigureAwait(false))!;

            if (await DisposalErrorAsync(book, asset, row, ct).ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            var (quote, taxError) = await SaleTaxAsync(row, ct).ConfigureAwait(false);

            if (taxError is not null)
            {
                return Fail(taxError);
            }

            var (adjustment, carrying) = Leaving(asset, row);
            var (posting, resolved) = row.Kind == AssetDisposalKind.Correction
                ? (CorrectionPosting(book, asset, row, -adjustment), [])
                : DisposalPosting(book, asset, row, adjustment, carrying, quote);

            Guid? journalId = null;

            // Nothing was ever charged on an asset corrected before its first run, so there is nothing to take back.
            if (posting.Lines.Count > 0)
            {
                var posted = await PostAutomaticAsync(book, posting, ct, resolved).ConfigureAwait(false);

                if (!posted.IsSuccess)
                {
                    return posted;
                }

                journalId = posted.Data;
            }

            if (row.Kind == AssetDisposalKind.Correction)
            {
                asset.Remove(row.DisposalDate, Actor, Now);
            }
            else
            {
                asset.MarkDisposed(row.DisposalDate, adjustment, Actor, Now);
            }

            row.MarkPosted(journalId, adjustment, carrying, quote?.TaxAmount ?? 0m, Actor, Now);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardAssetDisposalCommand request, CancellationToken ct)
    {
        var row = await unit.AssetDisposals.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Disposal not found.");
        }

        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft disposal can be discarded.");
    }

    /// <summary>The depreciation a disposal adds or takes back, and what is left of the cost after it. A correction takes back all these books charged.</summary>
    private static (decimal Adjustment, decimal Carrying) Leaving(FixedAsset asset, AssetDisposal row)
    {
        var adjustment = row.Kind == AssetDisposalKind.Correction
            ? asset.OpeningDepreciation - asset.AccumulatedDepreciation
            : asset.DisposalAdjustment(row.DisposalDate);

        return (adjustment, asset.CarryingAmount - adjustment);
    }

    private async Task<string?> DisposalErrorAsync(AccountingBook book, FixedAsset asset, AssetDisposal row, CancellationToken ct)
    {
        if (row.DisposalDate > Today)
        {
            return "Record a disposal once it has happened.";
        }

        if (asset.DisposalProblem(row.DisposalDate) is { } problem)
        {
            return problem;
        }

        // A person prepares a disposal, so a closed period refuses it instead of moving it to a later one.
        var period = await ChoosePeriodAsync(book.Id, row.DisposalDate, false, false, ct).ConfigureAwait(false);

        if (period.Error is not null)
        {
            return period.Error;
        }

        return row.MoneyAccountId is { } money
            ? await PaymentAccountErrorAsync(book, money, row.MoneyBranchId, ct, receiving: true).ConfigureAwait(false)
            : null;
    }

    private async Task<(TaxQuoteResponse? Quote, string? Error)> SaleTaxAsync(AssetDisposal row, CancellationToken ct)
    {
        if (row.TaxCodeId is not { } code)
        {
            return (null, null);
        }

        var quote = await Handle(new GetTaxQuoteQuery(row.BookId, null, code, row.DisposalDate, row.Proceeds, nameof(TaxDirection.Output)), ct)
            .ConfigureAwait(false);

        return quote.IsSuccess ? (quote.Data, null) : (null, quote.Message);
    }

    /// <summary>
    /// Depreciation up to the month before, then the asset and all its depreciation off the books. The sale price and the carrying
    /// amount both go to the disposal account, so its balance is the gain or loss and the VAT line rests on the price.
    /// </summary>
    private static (PostingRequest Posting, LedgerLine[] Resolved) DisposalPosting(AccountingBook book, FixedAsset asset, AssetDisposal row,
        decimal adjustment, decimal carrying, TaxQuoteResponse? quote)
    {
        var branch = asset.BranchId;
        var lines = new List<PostingLine>();

        if (adjustment != 0m)
        {
            lines.Add(new PostingLine(PostingRoles.Depreciation, branch, Math.Max(adjustment, 0m), Math.Max(-adjustment, 0m)));
            lines.Add(new PostingLine(PostingRoles.AccumulatedDepreciation, branch, Math.Max(-adjustment, 0m), Math.Max(adjustment, 0m)));
        }

        if (asset.Cost - carrying is > 0m and var depreciation)
        {
            lines.Add(new PostingLine(PostingRoles.AccumulatedDepreciation, branch, depreciation, 0m, "Depreciation of the asset that left"));
        }

        if (carrying > 0m)
        {
            lines.Add(new PostingLine(PostingRoles.AssetDisposal, branch, carrying, 0m, "Carrying amount"));
        }

        var resolved = new List<LedgerLine> { new(asset.AssetAccountId, branch, 0m, asset.Cost, "Cost of the asset that left") };

        if (row.Proceeds > 0m)
        {
            var tax = quote is null ? null : new PostingTax(TaxDirection.Output, quote.TaxCodeId, quote.RatePercent, quote.TaxableAmount, quote.TaxAmount);
            lines.Add(new PostingLine(PostingRoles.AssetDisposal, branch, 0m, row.Proceeds, "Sale price", tax));

            if (quote is { TaxAmount: > 0m })
            {
                lines.Add(new PostingLine(PostingRoles.VatOutput, branch, 0m, quote.TaxAmount));
            }

            resolved.Add(new LedgerLine(row.MoneyAccountId!.Value, row.MoneyBranchId, row.Proceeds + (quote?.TaxAmount ?? 0m), 0m, row.Reference));
        }

        var what = row.Kind == AssetDisposalKind.Sale ? "Sale" : "Write-off";
        return (Request(book, row, JournalSources.AssetDisposal, $"{what} of asset {asset.Code} {Clip(asset.Name, 150)}. {Clip(row.Reason, 200)}", lines),
            resolved.ToArray());
    }

    private static PostingRequest CorrectionPosting(AccountingBook book, FixedAsset asset, AssetDisposal row, decimal charged)
    {
        PostingLine[] lines = charged == 0m ? [] :
        [
            new PostingLine(PostingRoles.AccumulatedDepreciation, asset.BranchId, charged, 0m),
            new PostingLine(PostingRoles.Depreciation, asset.BranchId, 0m, charged)
        ];

        return Request(book, row, JournalSources.AssetCorrection,
            $"Depreciation taken back: asset {asset.Code} was registered by mistake. {Clip(row.Reason, 200)}", lines);
    }

    private static PostingRequest Request(AccountingBook book, AssetDisposal row, string source, string narration, IReadOnlyList<PostingLine> lines)
    {
        return new PostingRequest(book.LegalOwnerId, source, row.Id.ToString("D"), row.DisposalDate, narration, lines);
    }
}
