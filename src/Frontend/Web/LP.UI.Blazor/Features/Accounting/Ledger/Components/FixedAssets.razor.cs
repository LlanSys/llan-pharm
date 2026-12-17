using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;
using LP.UI.Blazor.Features.Accounting.Ledger.Services;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Components;

/// <summary>
/// Fixed assets: the register, monthly depreciation, disposals, categories and the agreement with the ledger. One person prepares an
/// asset or a disposal and another approves or posts it.
/// </summary>
public partial class FixedAssets : IDisposable
{
    private const string SaleKind = "Sale";
    private const string WriteOffKind = "WriteOff";
    private const string CorrectionKind = "Correction";
    private const string DraftStatus = "Draft";
    private const string ActiveStatus = "Active";
    private const string AllStatuses = "";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Inject]
    private IAccountingLedgerClient Api { get; set; } = default!;

    [Inject]
    private IAuthSession AuthSession { get; set; } = default!;

    [Inject]
    private IJSRuntime Script { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public BookResponse Book { get; set; } = default!;

    [Parameter, EditorRequired]
    public IReadOnlyList<AccountResponse> Accounts { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<BranchOptionResponse> Branches { get; set; } = [];

    /// <summary>Raised after a journal is posted, so the rest of the page can reload.</summary>
    [Parameter]
    public EventCallback OnChanged
    {
        get; set;
    }

    private readonly CancellationTokenSource _lifetime = new();
    private Guid _loadedBookId;
    private bool _busy;
    private string? _message;
    private int _tab;

    private IReadOnlyList<AssetCategoryResponse> _categories = [];
    private IReadOnlyList<FixedAssetResponse> _assets = [];
    private IReadOnlyList<CashAccountResponse> _cash = [];
    private IReadOnlyList<TaxCodeResponse> _taxCodes = [];
    private IReadOnlyList<AssetDisposalResponse> _disposals = [];
    private DepreciationResponse? _depreciation;
    private AssetReconciliationResponse? _agreement;
    private DateTime? _agreementDate;
    private string _status = ActiveStatus;

    private FixedAssetResponse? _approving;
    private FixedAssetResponse? _charged;
    private IReadOnlyList<AssetChargeResponse> _charges = [];

    private bool _addingAsset;
    private Guid _categoryId;
    private Guid _branchId;
    private string _code = "";
    private string _name = "";
    private string _serial = "";
    private string _reference = "";
    private DateTime? _acquired;
    private DateTime? _inService;
    private decimal _cost;
    private decimal _residual;
    private int _life = 60;
    private bool _hasOpening;
    private decimal _opening;
    private DateTime? _openingThrough;

    private FixedAssetResponse? _leaving;
    private AssetDisposalResponse? _postingDisposal;
    private string _disposalKind = SaleKind;
    private DateTime? _disposalDate;
    private string _reason = "";
    private decimal _price;
    private Guid? _taxCodeId;
    private string _moneyKey = "";
    private Guid? _moneyBranchId;
    private string _saleReference = "";

    private bool _editingCategory;
    private Guid? _editedCategoryId;
    private string _categoryName = "";
    private Guid _categoryAccountId;
    private int _categoryLife = 60;
    private bool _categoryActive = true;

    private DateTime Today => Clock.GetLocalNow().Date;

    private bool CanPrepare => AuthSession.HasPermission("accounting.prepare_assets");

    private bool CanPost => AuthSession.HasPermission("accounting.post_assets");

    private IEnumerable<FixedAssetResponse> ShownAssets => _status == AllStatuses
        ? _assets
        : _assets.Where(item => string.Equals(item.Status, _status, StringComparison.Ordinal));

    private IEnumerable<AccountResponse> CostAccounts => Accounts.Where(account => account.Type == "Asset" && !account.IsHeader && !account.IsControl
        && account.IsActive && _cash.All(item => item.AccountId != account.Id));

    /// <summary>The active registered cash accounts, or every asset account that takes postings until the book registers one.</summary>
    private IEnumerable<MoneyOption> MoneyOptions => _cash.Count > 0
        ? _cash.Where(item => item.IsActive).Select(item => new MoneyOption(item.Id.ToString("D"),
            item.Name + (item.BranchId is null ? "" : $" ({BranchName(item.BranchId)})"), item.AccountId, item.BranchId, false))
        : Accounts.Where(account => account.Type == "Asset" && !account.IsHeader && !account.IsControl && account.IsActive)
            .Select(account => new MoneyOption(account.Id.ToString("D"), $"{account.Code} {account.Name}", account.Id, null, account.RequiresBranch));

    private MoneyOption? ChosenMoney => MoneyOptions.FirstOrDefault(item => string.Equals(item.Key, _moneyKey, StringComparison.Ordinal));

    private bool MoneyNeedsBranch => ChosenMoney?.NeedsBranch == true;

    private bool AssetReady => _categoryId != Guid.Empty && _branchId != Guid.Empty && !string.IsNullOrWhiteSpace(_code) && !string.IsNullOrWhiteSpace(_name)
        && _acquired is not null && _inService is not null && _cost > 0m && _residual >= 0m && _residual <= _cost && _life is >= 1 and <= 600
        && (!_hasOpening || _openingThrough is not null);

    private bool DisposalReady => _disposalDate is not null && !string.IsNullOrWhiteSpace(_reason)
        && (_disposalKind != SaleKind || (_price > 0m && ChosenMoney is not null && (!MoneyNeedsBranch || _moneyBranchId is not null)));

    private bool CategoryReady => !string.IsNullOrWhiteSpace(_categoryName) && _categoryLife is >= 1 and <= 600 && _categoryAccountId != Guid.Empty;

    protected override async Task OnParametersSetAsync()
    {
        if (Book.Id == _loadedBookId)
        {
            return;
        }

        _loadedBookId = Book.Id;
        _approving = null;
        _charged = null;
        _leaving = null;
        _postingDisposal = null;
        _addingAsset = false;
        _editingCategory = false;
        _agreement = null;
        _agreementDate = Today;
        _status = ActiveStatus;
        await RunAsync(LoadAsync);
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task LoadAsync()
    {
        var categories = await Api.GetAsync<IReadOnlyList<AssetCategoryResponse>>($"books/{Book.Id:D}/asset-categories", _lifetime.Token);
        var assets = await Api.GetAsync<IReadOnlyList<FixedAssetResponse>>($"books/{Book.Id:D}/fixed-assets", _lifetime.Token);
        var depreciation = await Api.GetAsync<DepreciationResponse>($"books/{Book.Id:D}/depreciation", _lifetime.Token);
        var disposals = await Api.GetAsync<IReadOnlyList<AssetDisposalResponse>>($"books/{Book.Id:D}/asset-disposals", _lifetime.Token);
        var cash = await Api.GetAsync<IReadOnlyList<CashAccountResponse>>($"books/{Book.Id:D}/cash-accounts", _lifetime.Token);
        var taxCodes = await Api.GetAsync<IReadOnlyList<TaxCodeResponse>>($"books/{Book.Id:D}/tax-codes", _lifetime.Token);

        if (!Accept(categories) || !Accept(assets) || !Accept(depreciation) || !Accept(disposals) || !Accept(cash) || !Accept(taxCodes))
        {
            return;
        }

        _categories = categories.Data ?? [];
        _assets = assets.Data ?? [];
        _depreciation = depreciation.Data;
        _disposals = disposals.Data ?? [];
        _cash = cash.Data ?? [];
        _taxCodes = taxCodes.Data ?? [];
        // The agreement on screen was worked out before the change.
        _agreement = null;
    }

    private void StartAsset()
    {
        _addingAsset = true;
        _approving = null;
        _leaving = null;
        _branchId = Branches.Count == 1 ? Branches[0].Id : Guid.Empty;
        _code = "";
        _name = "";
        _serial = "";
        _reference = "";
        _acquired = Today;
        _inService = Today;
        _cost = 0m;
        _residual = 0m;
        _hasOpening = false;
        _opening = 0m;
        _openingThrough = null;
        var active = _categories.Where(item => item.IsActive).ToArray();
        CategoryChosen(active.Length == 1 ? active[0].Id : Guid.Empty);
    }

    private void CategoryChosen(Guid id)
    {
        _categoryId = id;
        _life = _categories.FirstOrDefault(item => item.Id == id)?.UsefulLifeMonths ?? _life;
    }

    private void AcquiredChosen(DateTime? date)
    {
        if (_inService == _acquired || _inService < date)
        {
            _inService = date;
        }

        _acquired = date;
    }

    private async Task SaveAssetAsync()
    {
        var code = _code.Trim();
        await WriteAsync(() => Api.PostAsync("fixed-assets", new CreateFixedAssetRequest(Book.Id, _categoryId, _branchId, code, _name.Trim(), Given(_serial),
                Given(_reference), DateOnly.FromDateTime(_acquired!.Value), DateOnly.FromDateTime(_inService!.Value), _cost, _residual, _life,
                _hasOpening ? _opening : 0m, _hasOpening ? DateOnly.FromDateTime(_openingThrough!.Value) : null), _lifetime.Token),
            $"Asset {code} is prepared. Someone else must approve it before it depreciates.", () =>
            {
                _addingAsset = false;
                _status = DraftStatus;
            });
    }

    private async Task ApproveAsync()
    {
        var asset = _approving!;
        await WriteAsync(() => Api.PostAsync($"fixed-assets/{asset.Id:D}/approve", null, _lifetime.Token),
            $"Asset {asset.Code} is on the register.", () =>
            {
                _approving = null;
                _status = ActiveStatus;
            });
    }

    private async Task DiscardAssetAsync(FixedAssetResponse asset)
    {
        await WriteAsync(() => Api.PostAsync($"fixed-assets/{asset.Id:D}/discard", null, _lifetime.Token), $"Asset {asset.Code} is discarded.", () => { });
    }

    private async Task ShowChargesAsync(FixedAssetResponse asset)
    {
        await RunAsync(async () =>
        {
            var result = await Api.GetAsync<IReadOnlyList<AssetChargeResponse>>($"fixed-assets/{asset.Id:D}/charges", _lifetime.Token);

            if (Accept(result))
            {
                _charged = asset;
                _charges = result.Data ?? [];
            }
        });
    }

    private async Task RunDepreciationAsync()
    {
        await RunAsync(async () =>
        {
            var result = await Api.PostForAsync<DepreciationPostedResponse>($"books/{Book.Id:D}/depreciation/run", null, _lifetime.Token);

            if (!Accept(result))
            {
                return;
            }

            _message = result.Data is { Months: > 0 } posted
                ? $"Posted {Money(posted.Total)} of depreciation for {posted.Months} month(s)."
                : "No depreciation is due.";

            await LoadAsync();
            await OnChanged.InvokeAsync();
        });
    }

    private void StartDisposal(FixedAssetResponse asset)
    {
        _leaving = asset;
        _addingAsset = false;
        _charged = null;
        _disposalKind = SaleKind;
        _disposalDate = Today;
        _reason = "";
        _price = 0m;
        _taxCodeId = null;
        _saleReference = "";
        var options = MoneyOptions.ToArray();
        MoneyChosen(options.Length == 1 ? options[0].Key : "");
    }

    private void MoneyChosen(string key)
    {
        _moneyKey = key;
        _moneyBranchId = MoneyNeedsBranch && Branches.Count == 1 ? Branches[0].Id : null;
    }

    private async Task SaveDisposalAsync()
    {
        var asset = _leaving!;
        var sale = _disposalKind == SaleKind;
        var money = ChosenMoney;
        await WriteAsync(() => Api.PostAsync("asset-disposals", new CreateAssetDisposalRequest(asset.Id, _disposalKind, DateOnly.FromDateTime(_disposalDate!.Value),
                _reason.Trim(), sale ? _price : 0m, sale ? _taxCodeId : null, sale ? money!.AccountId : null, sale ? money!.BranchId ?? _moneyBranchId : null,
                sale ? Given(_saleReference) : null), _lifetime.Token),
            $"{KindName(_disposalKind)} of {asset.Code} is prepared. Someone else must post it.", () =>
            {
                _leaving = null;
                _tab = 2;
            });
    }

    private async Task PostDisposalAsync()
    {
        var row = _postingDisposal!;
        await WriteAsync(() => Api.PostAsync($"asset-disposals/{row.Id:D}/post", null, _lifetime.Token), $"{KindName(row.Kind)} of {row.AssetCode} is posted.",
            () => _postingDisposal = null, true);
    }

    private async Task DiscardDisposalAsync(AssetDisposalResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"asset-disposals/{row.Id:D}/discard", null, _lifetime.Token), $"{KindName(row.Kind)} of {row.AssetCode} is discarded.",
            () => { });
    }

    private async Task AddStarterCategoriesAsync()
    {
        await RunAsync(async () =>
        {
            var result = await Api.PostForAsync<int>($"books/{Book.Id:D}/asset-categories/template", null, _lifetime.Token);

            if (Accept(result))
            {
                _message = result.Data > 0
                    ? $"Added {result.Data} categories. Check that their useful lives suit your policy."
                    : "Nothing was added. Every matching asset account already has a category.";

                await LoadAsync();
            }
        });
    }

    private void StartCategory(AssetCategoryResponse? category)
    {
        _editingCategory = true;
        _editedCategoryId = category?.Id;
        _categoryName = category?.Name ?? "";
        _categoryAccountId = category?.AssetAccountId ?? Guid.Empty;
        _categoryLife = category?.UsefulLifeMonths ?? 60;
        _categoryActive = category?.IsActive ?? true;
    }

    private async Task SaveCategoryAsync()
    {
        var name = _categoryName.Trim();
        await WriteAsync(() => _editedCategoryId is { } id
                ? Api.PutAsync($"asset-categories/{id:D}", new UpdateAssetCategoryRequest(name, _categoryLife, _categoryActive), _lifetime.Token)
                : Api.PostAsync("asset-categories", new CreateAssetCategoryRequest(Book.Id, name, _categoryAccountId, _categoryLife), _lifetime.Token),
            $"{name} is saved.", () => _editingCategory = false);
    }

    private async Task CheckAgreementAsync()
    {
        if (_agreementDate is not { } date)
        {
            _message = "Choose a date.";
            return;
        }

        await RunAsync(async () =>
        {
            var result = await Api.GetAsync<AssetReconciliationResponse>(
                $"books/{Book.Id:D}/asset-reconciliation?asAt={Day(DateOnly.FromDateTime(date))}", _lifetime.Token);

            if (Accept(result))
            {
                _agreement = result.Data;
            }
        });
    }

    private Task DownloadRegisterAsync()
    {
        List<IReadOnlyList<object?>> rows =
        [
            [Book.Name, Book.Currency],
            ["Fixed asset register", Day(DateOnly.FromDateTime(Today)), _status == AllStatuses ? "All statuses" : _status],
            [],
            ["Code", "Name", "Category", "Branch", "Serial number", "Reference", "Acquired", "In use from", "Useful life (months)", "Cost", "Residual value",
                "Brought forward", "Accumulated depreciation", "Depreciated to", "Carrying amount", "Status", "Left on"]
        ];

        rows.AddRange(ShownAssets.Select(item => (IReadOnlyList<object?>)[item.Code, item.Name, item.Category, BranchName(item.BranchId), item.SerialNumber,
            item.Reference, item.AcquisitionDate, item.InServiceDate, item.UsefulLifeMonths, item.Cost, item.ResidualValue, item.OpeningDepreciation,
            item.AccumulatedDepreciation, item.DepreciatedTo, item.CarryingAmount, item.Status, item.DisposalDate]));

        return RunAsync(async () =>
        {
            try
            {
                await ReportDownload.SaveAsync(Script, $"fixed-assets-{Book.Code}-{Day(DateOnly.FromDateTime(Today))}.csv", rows, _lifetime.Token);
            }
            catch (JSException)
            {
                _message = "The download could not start. Please try again.";
            }
        });
    }

    private async Task RunAsync(Func<Task> work)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;

        try
        {
            await work();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page closed.
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task WriteAsync(Func<Task<AppResponse<Guid>>> write, string success, Action after, bool changesLedger = false)
    {
        await RunAsync(async () =>
        {
            if (!Accept(await write()))
            {
                return;
            }

            after();
            _message = success;
            await LoadAsync();

            if (changesLedger)
            {
                await OnChanged.InvokeAsync();
            }
        });
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _message = UserMessageSanitizer.Normalize(response.Message, "The fixed assets request could not be completed.");
        return false;
    }

    private bool Mine(string actor)
    {
        return string.Equals(actor, AuthSession.CurrentUser?.AppUserId, StringComparison.Ordinal);
    }

    private string PreparedBy(string id, string name)
    {
        return "Prepared by " + (Mine(id) ? "you" : name);
    }

    private string BranchName(Guid? id)
    {
        return id is null ? "" : Branches.FirstOrDefault(branch => branch.Id == id)?.Name ?? "Other branch";
    }

    /// <summary>What posting a disposal will do, in words, so the second person can check the figures first.</summary>
    private static string Effect(AssetDisposalResponse row)
    {
        if (row.Kind == CorrectionKind)
        {
            return row.DepreciationAdjustment == 0m
                ? "Takes the asset off the register. Nothing posts, because no depreciation was charged."
                : $"Takes the asset off the register and takes back {Money(-row.DepreciationAdjustment)} of depreciation. Its cost stays in the ledger.";
        }

        var depreciation = row.DepreciationAdjustment switch
        {
            > 0m => $" {Money(row.DepreciationAdjustment)} of depreciation is charged up to the month before.",
            < 0m => $" {Money(-row.DepreciationAdjustment)} of depreciation for the month it left is taken back.",
            _ => ""
        };

        return $"Carrying amount {Money(row.CarryingAmount)}; {GainOrLoss(row.GainOrLoss)}.{depreciation}";
    }

    private static string GainOrLoss(decimal value)
    {
        return value switch
        {
            > 0m => $"gain of {Money(value)}",
            < 0m => $"loss of {Money(-value)}",
            _ => "no gain or loss"
        };
    }

    private static string KindName(string kind)
    {
        return kind switch
        {
            SaleKind => "Sale",
            WriteOffKind => "Write-off",
            _ => "Correction"
        };
    }

    private static string StatusName(string status)
    {
        return status switch
        {
            "Active" => "In use",
            "Draft" => "Awaiting approval",
            "Removed" => "Registered by mistake",
            _ => status
        };
    }

    private static Color StatusColor(string status)
    {
        return status switch
        {
            "Active" or "Posted" => Color.Success,
            "Draft" => Color.Warning,
            _ => Color.Default
        };
    }

    private static string? Given(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string Money(decimal value)
    {
        return value < 0m ? $"({(-value).ToString("N2", Culture)})" : value.ToString("N2", Culture);
    }

    private static string Day(DateOnly value)
    {
        return value.ToString("yyyy-MM-dd", Culture);
    }

    private static string Month(DateOnly value)
    {
        return value.ToString("MMMM yyyy", Culture);
    }

    private sealed record MoneyOption(string Key, string Label, Guid AccountId, Guid? BranchId, bool NeedsBranch);
}
