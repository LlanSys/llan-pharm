using System.Globalization;
using LP.Application.Features.Accounting.Assets;
using LP.Application.Features.Accounting.Posting;
using LP.Domain.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    private const int DepreciationRunsShown = 60;

    public async Task<AppResponse<DepreciationResponse>> Handle(GetDepreciationQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<DepreciationResponse>("Set of books not found.");
        }

        var plan = await PlanDepreciationAsync(book, ct).ConfigureAwait(false);
        var runs = await unit.DepreciationRuns.ListAsync(query => query.Where(item => item.BookId == book.Id)
            .OrderByDescending(item => item.Month).ThenByDescending(item => item.Number).Take(DepreciationRunsShown), ct).ConfigureAwait(false);

        var names = await NamesAsync(runs.Select(item => item.CreatedBy), ct).ConfigureAwait(false);

        return AppResponses.Success(new DepreciationResponse(book.Id,
            plan.Months.Select(item => new DepreciationDueResponse(item.Month, item.Charges.Count, item.Charges.Sum(charge => charge.Amount))).ToArray(),
            plan.Held.Select(item => $"{item.Code} {item.Name}").ToArray(),
            runs.Select(item => new DepreciationRunResponse(item.Id, item.Month, item.Number, item.AssetCount, item.Total, item.JournalId,
                names[item.CreatedBy], item.RunAt)).ToArray()));
    }

    public Task<AppResponse<DepreciationPostedResponse>> Handle(RunDepreciationCommand request, CancellationToken ct)
    {
        return PostDepreciationAsync(request.BookId, ct);
    }

    public async Task<AppResponse<DepreciationSweepResponse>> Handle(ProcessDepreciationCommand request, CancellationToken ct)
    {
        // Once a day is enough: a month ends once, and assets registered during a day are caught up together the next day.
        var today = new DateTimeOffset(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var done = unit.DepreciationRuns.FindAll().Where(item => item.RunAt >= today).Select(item => item.BookId);
        var books = await unit.FixedAssets.ListAsync(query => query
            .Where(item => item.Status == AssetStatus.Active && item.AccumulatedDepreciation < item.Cost - item.ResidualValue && !done.Contains(item.BookId))
            .Select(item => item.BookId).Distinct(), ct).ConfigureAwait(false);

        int posted = 0, failed = 0;

        foreach (var bookId in books)
        {
            var result = await PostDepreciationAsync(bookId, ct).ConfigureAwait(false);
            posted += result.IsSuccess ? result.Data!.Months : 0;
            failed += result.IsSuccess ? 0 : 1;
        }

        return AppResponses.Success(new DepreciationSweepResponse(posted, failed));
    }

    /// <summary>
    /// Posts every due month of a book, oldest first, as one journal a month through the posting contract. A month is due when it has
    /// ended, its period is open and some asset is behind its schedule, so running again posts nothing.
    /// </summary>
    private Task<AppResponse<DepreciationPostedResponse>> PostDepreciationAsync(Guid bookId, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(bookId, ct).ConfigureAwait(false);
            var book = await BookAsync(bookId, ct).ConfigureAwait(false);

            if (book is null)
            {
                return AppResponses.Failure<DepreciationPostedResponse>("Set of books not found.");
            }

            var plan = await PlanDepreciationAsync(book, ct).ConfigureAwait(false);
            var numbers = (await unit.DepreciationRuns.ListAsync(query => query.Where(item => item.BookId == bookId)
                .GroupBy(item => item.Month).Select(group => new { group.Key, Last = group.Max(item => item.Number) }), ct).ConfigureAwait(false))
                .ToDictionary(item => item.Key, item => item.Last);

            foreach (var (month, charges) in plan.Months)
            {
                var number = numbers.GetValueOrDefault(month) + 1;
                var name = month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                var lines = charges.GroupBy(item => item.Asset.BranchId).OrderBy(group => group.Key).SelectMany(group =>
                {
                    var total = group.Sum(item => item.Amount);
                    return new[]
                    {
                        new PostingLine(PostingRoles.Depreciation, group.Key, total, 0m),
                        new PostingLine(PostingRoles.AccumulatedDepreciation, group.Key, 0m, total)
                    };
                }).ToArray();

                var posted = await PostAutomaticAsync(book, new PostingRequest(book.LegalOwnerId, JournalSources.Depreciation,
                    FormattableString.Invariant($"{name}/{number}"), StraightLine.MonthEnd(month), $"Depreciation for {name}", lines), ct).ConfigureAwait(false);

                if (!posted.IsSuccess)
                {
                    return AppResponses.Failure<DepreciationPostedResponse>(posted.Message);
                }

                var run = new DepreciationRun(bookId, month, number, posted.Data, charges.Sum(item => item.Amount), charges.Count, Actor, Now)
                {
                    TenantId = tenant.TenantId
                };

                await unit.DepreciationRuns.CreateAsync(run, ct).ConfigureAwait(false);

                foreach (var (asset, amount) in charges)
                {
                    asset.Charge(month, amount, Actor, Now);
                    await unit.DepreciationCharges.CreateAsync(new DepreciationCharge(bookId, run.Id, asset.Id, month, amount, Actor)
                    {
                        TenantId = tenant.TenantId
                    }, ct).ConfigureAwait(false);
                }
            }

            foreach (var asset in plan.Months.SelectMany(item => item.Charges).Select(item => item.Asset).Distinct())
            {
                await unit.FixedAssets.UpdateAsync(asset, ct).ConfigureAwait(false);
            }

            return AppResponses.Success(new DepreciationPostedResponse(plan.Months.Count,
                plan.Months.Sum(item => item.Charges.Sum(charge => charge.Amount))));
        }, ct);
    }

    /// <summary>
    /// The months to charge, oldest first. An asset registered late is charged in the open months it missed; months already closed are
    /// caught up in the first open one. An asset at an inactive branch cannot post and is held.
    /// </summary>
    private async Task<DepreciationPlan> PlanDepreciationAsync(AccountingBook book, CancellationToken ct)
    {
        var assets = await unit.FixedAssets.ListAsync(query => query.Where(item => item.BookId == book.Id && item.Status == AssetStatus.Active)
            .OrderBy(item => item.Code), ct).ConfigureAwait(false);

        if (assets.Count == 0)
        {
            return new DepreciationPlan([], []);
        }

        var today = Today;
        var periods = await unit.Periods.ListAsync(query => query.Where(item => item.BookId == book.Id && item.Status == PeriodStatus.Open
            && item.Number != FiscalPeriod.AdjustmentNumber && item.EndDate < today).OrderBy(item => item.StartDate), ct).ConfigureAwait(false);

        var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);
        var reached = assets.ToDictionary(item => item.Id, item => item.AccumulatedDepreciation);
        var months = new List<(DateOnly Month, IReadOnlyList<(FixedAsset Asset, decimal Amount)> Charges)>();
        var held = new HashSet<FixedAsset>();

        foreach (var month in periods.Select(item => StraightLine.MonthOf(item.StartDate)))
        {
            var charges = new List<(FixedAsset Asset, decimal Amount)>();

            foreach (var asset in assets)
            {
                var amount = asset.DepreciationTo(month) - reached[asset.Id];

                if (amount <= 0m)
                {
                    continue;
                }

                if (!branches.Contains(asset.BranchId))
                {
                    held.Add(asset);
                    continue;
                }

                charges.Add((asset, amount));
                reached[asset.Id] += amount;
            }

            if (charges.Count > 0)
            {
                months.Add((month, charges));
            }
        }

        return new DepreciationPlan(months, held.ToArray());
    }

    /// <summary>The close checklist's view of one period: is every asset charged up to its month, and does the register agree with the ledger?</summary>
    private async Task AddAssetChecksAsync(CloseChecks checks, AccountingBook book, FiscalPeriod period, CancellationToken ct)
    {
        if (!period.IsAdjustment)
        {
            var month = StraightLine.MonthOf(period.StartDate);
            var assets = await unit.FixedAssets.ListAsync(query => query.Where(item => item.BookId == book.Id && item.Status == AssetStatus.Active), ct)
                .ConfigureAwait(false);

            var due = assets.Select(item => item.DueFor(month)).Where(amount => amount > 0m).ToArray();

            checks.Require("Depreciation is posted", due.Length == 0 ? null
                    : $"{Amount(due.Sum())} is due on {due.Length} asset(s). Run depreciation under Fixed Assets.",
                "No fixed asset has depreciation due.");
        }

        var result = await Handle(new GetAssetReconciliationQuery(book.Id, period.EndDate), ct).ConfigureAwait(false);

        if (result.Data is { HasAssets: false } empty)
        {
            checks.Advise("Fixed asset register", empty.Rows.Count == 0 ? null
                : "The ledger holds fixed assets and the register is empty. Register them so they depreciate.");
            return;
        }

        checks.Require("Fixed assets agree with the ledger", !result.IsSuccess ? result.Message
                : Differences(result.Data!.Rows.GroupBy(row => row.Account, StringComparer.Ordinal)
                    .Select(group => (group.Key, group.Sum(row => Math.Abs(row.Difference))))),
            "Cost and accumulated depreciation agree with the register.");
    }

    private sealed record DepreciationPlan(IReadOnlyList<(DateOnly Month, IReadOnlyList<(FixedAsset Asset, decimal Amount)> Charges)> Months,
        IReadOnlyList<FixedAsset> Held);
}
