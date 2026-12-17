using LP.Application.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// Fixed assets (M13.8): categories, the register, monthly straight-line depreciation and disposal. The register never posts a
/// purchase: a supplier bill, a cash payment or an opening journal has already put the cost in the category's account, and the
/// reconciliation shows when the two disagree.
/// </summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<GetAssetCategoriesQuery, AppResponse<IReadOnlyList<AssetCategoryResponse>>>,
    IRequestHandler<ApplyAssetCategoryTemplateCommand, AppResponse<int>>,
    IRequestHandler<CreateAssetCategoryCommand, AppResponse<Guid>>,
    IRequestHandler<UpdateAssetCategoryCommand, AppResponse<Guid>>,
    IRequestHandler<GetFixedAssetsQuery, AppResponse<IReadOnlyList<FixedAssetResponse>>>,
    IRequestHandler<GetAssetChargesQuery, AppResponse<IReadOnlyList<AssetChargeResponse>>>,
    IRequestHandler<CreateFixedAssetCommand, AppResponse<Guid>>,
    IRequestHandler<ApproveFixedAssetCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardFixedAssetCommand, AppResponse<Guid>>,
    IRequestHandler<GetDepreciationQuery, AppResponse<DepreciationResponse>>,
    IRequestHandler<RunDepreciationCommand, AppResponse<DepreciationPostedResponse>>,
    IRequestHandler<ProcessDepreciationCommand, AppResponse<DepreciationSweepResponse>>,
    IRequestHandler<GetAssetDisposalsQuery, AppResponse<IReadOnlyList<AssetDisposalResponse>>>,
    IRequestHandler<CreateAssetDisposalCommand, AppResponse<Guid>>,
    IRequestHandler<PostAssetDisposalCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardAssetDisposalCommand, AppResponse<Guid>>,
    IRequestHandler<GetAssetReconciliationQuery, AppResponse<AssetReconciliationResponse>>
{
    private const int AssetListLimit = 1000;

    private static readonly string[] AssetRoles = [PostingRoles.Depreciation, PostingRoles.AccumulatedDepreciation, PostingRoles.AssetDisposal];

    public async Task<AppResponse<IReadOnlyList<AssetCategoryResponse>>> Handle(GetAssetCategoriesQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<AssetCategoryResponse>>("Set of books not found.");
        }

        var rows = await unit.AssetCategories.ListAsync(query => query.Where(item => item.BookId == request.BookId).OrderBy(item => item.Name), ct)
            .ConfigureAwait(false);

        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.AssetAccountId), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<AssetCategoryResponse>>(rows.Select(item => new AssetCategoryResponse(item.Id, item.BookId,
            item.Name, item.AssetAccountId, Label(accounts, item.AssetAccountId), item.UsefulLifeMonths, item.IsActive)).ToArray());
    }

    public Task<AppResponse<int>> Handle(ApplyAssetCategoryTemplateCommand request, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(request.BookId, ct).ConfigureAwait(false);

            if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
            {
                return AppResponses.Failure<int>("Set of books not found.");
            }

            var accounts = (await unit.Accounts.ListAsync(query => query.Where(item => item.BookId == request.BookId), ct).ConfigureAwait(false))
                .ToDictionary(item => item.Code, StringComparer.Ordinal);

            var existing = await unit.AssetCategories.ListAsync(query => query.Where(item => item.BookId == request.BookId), ct).ConfigureAwait(false);
            var added = 0;

            foreach (var template in AssetCategoryTemplate.Categories)
            {
                if (!accounts.TryGetValue(template.AccountCode, out var account) || existing.Exists(item => item.AssetAccountId == account.Id
                    || string.Equals(item.Name, template.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                if (await AssetAccountErrorAsync(request.BookId, account.Id, ct).ConfigureAwait(false) is not null)
                {
                    continue;
                }

                await unit.AssetCategories.CreateAsync(new AssetCategory(request.BookId, template.Name, account.Id, template.UsefulLifeMonths, Actor)
                {
                    TenantId = tenant.TenantId
                }, ct).ConfigureAwait(false);

                added++;
            }

            return AppResponses.Success(added);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(CreateAssetCategoryCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            if (await BookAsync(input.BookId, ct).ConfigureAwait(false) is null)
            {
                return Fail("Set of books not found.");
            }

            if (await CategoryNameTakenAsync(input.BookId, null, input.Name, ct).ConfigureAwait(false))
            {
                return Fail("A category with this name already exists.");
            }

            if (await AssetAccountErrorAsync(input.BookId, input.AssetAccountId, ct).ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            var row = new AssetCategory(input.BookId, input.Name, input.AssetAccountId, input.UsefulLifeMonths, Actor) { TenantId = tenant.TenantId };
            await unit.AssetCategories.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(UpdateAssetCategoryCommand request, CancellationToken ct)
    {
        var row = await unit.AssetCategories.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Asset category not found.");
        }

        if (await CategoryNameTakenAsync(row.BookId, row.Id, request.Request.Name, ct).ConfigureAwait(false))
        {
            return Fail("A category with this name already exists.");
        }

        row.Update(request.Request.Name, request.Request.UsefulLifeMonths, request.Request.IsActive, Actor, Now);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<IReadOnlyList<FixedAssetResponse>>> Handle(GetFixedAssetsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<FixedAssetResponse>>("Set of books not found.");
        }

        AssetStatus? status = request.Status is null ? null : Enum.Parse<AssetStatus>(request.Status);
        var rows = await unit.FixedAssets.ListAsync(query => query.Where(item => item.BookId == request.BookId && (status == null || item.Status == status))
            .OrderBy(item => item.Code).ThenBy(item => item.CreatedAt).Take(AssetListLimit), ct).ConfigureAwait(false);

        var categories = (await unit.AssetCategories.ListAsync(query => query.Where(item => item.BookId == request.BookId), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => item.Name);

        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.AssetAccountId), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.ApprovedBy }), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<FixedAssetResponse>>(rows.Select(item => new FixedAssetResponse(item.Id, item.BookId, item.Code,
            item.Name, item.CategoryId, categories[item.CategoryId], Label(accounts, item.AssetAccountId), item.BranchId, item.SerialNumber, item.Reference,
            item.AcquisitionDate, item.InServiceDate, item.Cost, item.ResidualValue, item.UsefulLifeMonths, item.OpeningDepreciation, item.OpeningThrough,
            item.DepreciationTo(item.FirstMonth) - item.OpeningDepreciation, item.AccumulatedDepreciation, item.CarryingAmount,
            item.LastChargedMonth is { } last ? StraightLine.MonthEnd(last) : item.OpeningThrough, item.Status.ToString(), item.CreatedBy,
            names[item.CreatedBy], item.CreatedAt, Name(names, item.ApprovedBy), item.ApprovedAt, item.DisposalDate)).ToArray());
    }

    public async Task<AppResponse<IReadOnlyList<AssetChargeResponse>>> Handle(GetAssetChargesQuery request, CancellationToken ct)
    {
        if (!await unit.FixedAssets.AnyAsync(item => item.Id == request.Id, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<IReadOnlyList<AssetChargeResponse>>("Asset not found.");
        }

        var runs = unit.DepreciationRuns.FindAll();
        var rows = await unit.DepreciationCharges.ListAsync(query => query.Where(item => item.AssetId == request.Id)
            .Join(runs, charge => charge.RunId, run => run.Id, (charge, run) => new { charge.Month, charge.Amount, run.Number, run.JournalId })
            .OrderByDescending(item => item.Month).ThenByDescending(item => item.Number), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<AssetChargeResponse>>(rows.Select(item => new AssetChargeResponse(item.Month, item.Amount, item.JournalId))
            .ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateFixedAssetCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

            if (book is null)
            {
                return Fail("Set of books not found.");
            }

            var details = new AssetDetails(input.Name, input.SerialNumber, input.Reference, input.AcquisitionDate, input.InServiceDate, input.Cost,
                input.ResidualValue, input.UsefulLifeMonths, input.OpeningDepreciation, input.OpeningThrough);

            if (FixedAsset.Problem(details) is { } problem)
            {
                return Fail(problem);
            }

            if (input.AcquisitionDate > Today)
            {
                return Fail("Register an asset once it has been acquired.");
            }

            var category = await unit.AssetCategories.FirstOrDefaultAsync(item => item.Id == input.CategoryId && item.BookId == book.Id, ct)
                .ConfigureAwait(false);

            if (category is not { IsActive: true })
            {
                return Fail("Choose an active asset category of this set of books.");
            }

            if (!(await ActiveBranchesAsync(book, ct).ConfigureAwait(false)).Contains(input.BranchId))
            {
                return Fail("Choose an active branch of this legal owner.");
            }

            var code = input.Code.Trim().ToUpperInvariant();

            if (await unit.FixedAssets.AnyAsync(item => item.BookId == book.Id && item.Code == code && item.Status != AssetStatus.Discarded
                && item.Status != AssetStatus.Removed, ct).ConfigureAwait(false))
            {
                return Fail($"Asset code {code} is already used in this set of books.");
            }

            var asset = new FixedAsset(book.Id, category, input.BranchId, code, details, Actor) { TenantId = tenant.TenantId };

            if (await AssetSetupErrorAsync(asset, ct).ConfigureAwait(false) is { } setupError)
            {
                return Fail(setupError);
            }

            await unit.FixedAssets.CreateAsync(asset, ct).ConfigureAwait(false);
            return await SaveAsync(asset.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(ApproveFixedAssetCommand request, CancellationToken ct)
    {
        var located = await unit.FixedAssets.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Asset not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var asset = await unit.FixedAssets.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (asset is null || asset.Status != AssetStatus.Draft)
            {
                return Fail("Only a draft asset can be approved.");
            }

            if (!asset.CanApprove(Actor))
            {
                return Fail("An asset must be approved by someone other than the person who prepared it.");
            }

            if (await AssetSetupErrorAsync(asset, ct).ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            asset.Approve(Actor, Now);
            return await SaveAsync(asset.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardFixedAssetCommand request, CancellationToken ct)
    {
        var asset = await unit.FixedAssets.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (asset is null)
        {
            return Fail("Asset not found.");
        }

        return asset.Discard(Actor, Now) ? await SaveAsync(asset.Id, ct).ConfigureAwait(false) : Fail("Only a draft asset can be discarded.");
    }

    public async Task<AppResponse<AssetReconciliationResponse>> Handle(GetAssetReconciliationQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<AssetReconciliationResponse>("Set of books not found.");
        }

        var (bookId, asAt) = (request.BookId, request.AsAt);
        var assets = await unit.FixedAssets.ListAsync(query => query.Where(item => item.BookId == bookId && item.ApprovedAt != null), ct).ConfigureAwait(false);
        var categories = await unit.AssetCategories.ListAsync(query => query.Where(item => item.BookId == bookId), ct).ConfigureAwait(false);

        // A run posts on the last day of its month, so a month counts once that day is reached.
        var charged = (await unit.DepreciationCharges.ListAsync(query => query.Where(item => item.BookId == bookId)
            .GroupBy(item => new { item.AssetId, item.Month })
            .Select(group => new { group.Key.AssetId, group.Key.Month, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false))
            .ToLookup(item => item.AssetId);

        var cost = new Dictionary<(Guid Account, Guid? Branch), decimal>();
        var depreciation = new Dictionary<(Guid Account, Guid? Branch), decimal>();
        var depreciationAccount = await RoleAccountAsync(bookId, PostingRoles.AccumulatedDepreciation, ct).ConfigureAwait(false);

        foreach (var asset in assets)
        {
            var left = asset.DisposalDate <= asAt;
            var all = charged[asset.Id].Sum(item => item.Amount);
            var posted = charged[asset.Id].Where(item => StraightLine.MonthEnd(item.Month) <= asAt).Sum(item => item.Amount) - (left ? all : 0m);

            // A removed asset was never on the register, so only what its runs posted until the correction counts.
            if (asset.Status != AssetStatus.Removed && !left && asset.AcquisitionDate <= asAt)
            {
                var key = (asset.AssetAccountId, (Guid?)asset.BranchId);
                cost[key] = cost.GetValueOrDefault(key) + asset.Cost;
                posted += asset.OpeningDepreciation;
            }

            if (depreciationAccount is { } account && posted != 0m)
            {
                var key = (account, (Guid?)asset.BranchId);
                depreciation[key] = depreciation.GetValueOrDefault(key) + posted;
            }
        }

        var costAccounts = categories.Select(item => item.AssetAccountId).Concat(assets.Select(item => item.AssetAccountId)).ToHashSet();
        var ids = depreciationAccount is { } extra ? costAccounts.Append(extra).ToArray() : costAccounts.ToArray();
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == bookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= asAt);

        var ledger = (await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .Where(line => ids.Contains(line.AccountId))
            .GroupBy(line => new { line.AccountId, line.BranchId })
            .Select(group => new { group.Key.AccountId, group.Key.BranchId, Balance = group.Sum(line => line.Debit - line.Credit) }), ct).ConfigureAwait(false))
            .ToDictionary(item => (item.AccountId, item.BranchId), item => item.Balance);

        var accounts = await AccountsAsync(bookId, ids, ct).ConfigureAwait(false);
        var rows = cost.Keys.Concat(depreciation.Keys).Concat(ledger.Keys).Distinct().Select(key =>
        {
            var isCost = costAccounts.Contains(key.Item1);
            var register = (isCost ? cost : depreciation).GetValueOrDefault(key);
            var balance = isCost ? ledger.GetValueOrDefault(key) : -ledger.GetValueOrDefault(key);
            return new AssetReconciliationRow(key.Item1, Label(accounts, key.Item1), key.Item2, isCost ? "Cost" : "Depreciation", register, balance,
                register - balance);
        }).Where(row => row.RegisterBalance != 0m || row.LedgerBalance != 0m)
            .OrderBy(row => row.Account, StringComparer.Ordinal).ThenBy(row => row.BranchId).ToArray();

        return AppResponses.Success(new AssetReconciliationResponse(bookId, asAt, assets.Count > 0, rows));
    }

    private Task<bool> CategoryNameTakenAsync(Guid bookId, Guid? exceptId, string name, CancellationToken ct)
    {
        var wanted = name.Trim();
        return unit.AssetCategories.AnyAsync(item => item.BookId == bookId && item.Id != exceptId && item.Name == wanted, ct);
    }

    /// <summary>Asset cost sits in an ordinary asset account that suppliers' bills can reach: not a control, cash or accumulated depreciation account.</summary>
    private async Task<string?> AssetAccountErrorAsync(Guid bookId, Guid accountId, CancellationToken ct)
    {
        const string Rule = "Choose an active asset account for the cost, such as 1510 Fixtures, fittings and equipment.";
        var account = (await AccountsAsync(bookId, [accountId], ct).ConfigureAwait(false)).GetValueOrDefault(accountId);

        if (account is not { Type: AccountType.Asset, AcceptsPostings: true, IsControl: false }
            || await unit.CashAccounts.AnyAsync(item => item.BookId == bookId && item.AccountId == accountId, ct).ConfigureAwait(false))
        {
            return Rule;
        }

        return await RoleAccountAsync(bookId, PostingRoles.AccumulatedDepreciation, ct).ConfigureAwait(false) == accountId ? Rule : null;
    }

    /// <summary>
    /// What would later stop an asset's depreciation: posting roles without an account, or use that began before these books with no
    /// depreciation brought forward.
    /// </summary>
    private async Task<string?> AssetSetupErrorAsync(FixedAsset asset, CancellationToken ct)
    {
        var mapped = await unit.PostingRoles.ListAsync(query => query.Where(item => item.BookId == asset.BookId && AssetRoles.Contains(item.Role))
            .Select(item => item.Role), ct).ConfigureAwait(false);

        if (AssetRoles.Except(mapped, StringComparer.Ordinal).ToArray() is { Length: > 0 } missing)
        {
            return $"Posting role(s) {string.Join(", ", missing)} have no account. Complete the posting roles under Ledger, Chart Of Accounts first.";
        }

        var start = (await unit.Periods.ListAsync(query => query.Where(item => item.BookId == asset.BookId).OrderBy(item => item.StartDate).Take(1), ct)
            .ConfigureAwait(false))[0].StartDate;

        return asset.FirstMonth < start && asset.DepreciationTo(StraightLine.MonthOf(start).AddMonths(-1)) > asset.OpeningDepreciation
            ? $"These books start on {Day(start)} and the asset was in use before. Enter its depreciation up to {Day(start.AddDays(-1))} from your earlier records."
            : null;
    }
}
