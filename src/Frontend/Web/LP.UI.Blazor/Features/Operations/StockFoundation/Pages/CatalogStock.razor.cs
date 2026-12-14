using MudBlazor;
using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Operations.StockFoundation.Models;
using LP.UI.Blazor.Features.Operations.StockFoundation.Services;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.VisualBasic.FileIO;
namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private bool _busy;
    private string? _message;
    private bool Ready => AuthSession.CurrentUser is { TwoFactorEnabled: true, HasMfaProof: true };
    private IReadOnlyList<LegalOwnerResponse> _owners = [];
    private IReadOnlyList<OwnedBranchResponse> _branches = [];
    private IReadOnlyList<IngredientResponse> _ingredients = [];
    private IReadOnlyList<FormulationResponse> _formulations = [];
    private IReadOnlyList<ProductResponse> _products = [];
    private IReadOnlyList<PackResponse> _packs = [];
    private IReadOnlyList<LocationResponse> _locations = [];
    private IReadOnlyList<BatchResponse> _batches = [];
    private IReadOnlyList<StockDocumentResponse> _documents = [];
    private IReadOnlyList<StockTransferResponse> _transfers = [];
    private IReadOnlyList<BalanceResponse> _balances = [];
    private IReadOnlyList<MovementResponse> _movements = [];
    private bool _moreProducts, _moreBatches, _moreDocuments, _moreTransfers, _moreBalances, _moreMovements;
    private int _productPage, _batchPage, _documentPage, _transferPage, _balancePage, _movementPage, _referencePage;
    private string _search = "";
    private Guid _ownerId, _branchId, _productId, _formulationId, _locationId, _destinationId;
    private Guid? _quarantineId;
    private string _ownerCode = "", _ownerName = "", _registration = "", _zone = "Africa/Nairobi";
    private string _ingredientCode = "", _ingredientName = "";
    private string _formName = "", _dosageForm = "", _route = "", _release = "";
    private string _source = "", _sourceVersion = "", _permittedUse = "", _evidence = "";
    private string _sku = "", _productName = "", _category = "Retail", _baseUnit = "each", _manufacturer = "", _productRegistration = "";
    private bool _wholeContainer;
    private string _packName = "", _barcode = "", _scan = "";
    private long _unitsPerPack;
    private string _locationCode = "", _locationName = "", _locationKind = "Available";
    private string _lot = "", _reason = "", _reference = "", _kind = "Opening", _restrictionReason = "", _reasonCode = "";
    private DateOnly? _expiry;
    private bool _eligibleOnly;
    private Guid _documentOperation = Guid.CreateVersion7(), _transferOperation = Guid.CreateVersion7(), _receiveOperation = Guid.CreateVersion7(), _importOperation = Guid.CreateVersion7();
    private readonly List<ComponentDraft> _components = [new()];
    private readonly List<StockLineDraft> _lines = [new()];
    private readonly List<StockLineDraft> _transferLines = [new()];
    private readonly List<StockLineDraft> _receiveLines = [new()];
    private IBrowserFile? _importFile;
    private Guid _receiveTransferId;
    private string _receiveReference = "";

    protected override async Task OnInitializedAsync()
    {
        if (Ready)
        {
            await LoadAsync();
        }
    }
    private bool Can(string permission)
    {
        return AuthSession.HasPermission(permission);
    }

    private string LocationName(Guid id)
    {
        return _locations.FirstOrDefault(item => item.Id == id)?.Name ?? "Location outside this reference page";
    }

    private string BatchName(Guid id)
    {
        return _batches.FirstOrDefault(item => item.Id == id)?.Lot ?? "Batch outside this page";
    }

    private bool Mine(string actor)
    {
        return actor == AuthSession.CurrentUser?.AppUserId;
    }

    private async Task<IReadOnlyList<T>> ReadAsync<T>(string route, string query = "")
    {
        var result = await Api.ListAsync<T>(route, query);

        if (!result.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "Could not load this stock view.");
        }
        return result.Data?.Items ?? [];
    }
    // Saved shows as a toast: most forms sit far below the page's message line, so success would otherwise go unseen.
    private async Task<bool> ChangeAsync<T>(string route, T request, string? saved = null)
    {
        if (_busy)
        {
            return false;
        }
        _busy = true;
        _message = null;

        try
        {
            var result = await Api.WriteAsync(route, request);

            if (!result.IsSuccess)
            {
                var detail = result.Error?.ValidationErrors is { Count: > 0 } errors
                    ? string.Join(" ", errors.SelectMany(pair => pair.Value.Select(value => pair.Key + ": " + value))) : result.Message;

                _message = UserMessageSanitizer.Normalize(detail, "The operation could not be completed. Refresh and review the source data.");
                return false;
            }
            await LoadCoreAsync();
            if (saved is not null)
            {
                Snackbar.Add(saved, Severity.Success);
            }
            return true;
        }
        finally { _busy = false; }
    }
    private async Task LoadAsync()
    {
        if (_busy)
        {
            return;
        }
        _busy = true;
        _message = null;

        try
        {
            await LoadCoreAsync();
        }
        finally { _busy = false; }
    }
    private async Task LoadCoreAsync()
    {
        var page = "?page=" + _referencePage.ToString(CultureInfo.InvariantCulture);

        if (Can("branches.view"))
        {
            _owners = await ReadAsync<LegalOwnerResponse>("owners", page);
            _branches = await ReadAsync<OwnedBranchResponse>("branches", page);
        }

        if (Can("catalog.view"))
        {
            _ingredients = await ReadAsync<IngredientResponse>("ingredients", page);
            _formulations = await ReadAsync<FormulationResponse>("formulations", page);
            await ProductsAsync();
        }
        _locations = await ReadAsync<LocationResponse>("locations", page);
        await ProductDetailsAsync();
        await DocumentsAsync();
        await TransfersAsync();
        await BalancesAsync();
        await MovementsAsync();
        await AuthorityAsync();
    }
    private async Task ProductsAsync()
    {
        var result = await Api.ListAsync<ProductResponse>("products", $"?page={_productPage}&search={Uri.EscapeDataString(_search)}");
        _products = result.Data?.Items ?? [];
        _moreProducts = result.Data?.HasMore == true;

        if (!result.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "Could not load products.");
        }
    }
    private async Task ProductDetailsAsync()
    {
        var filter = _productId == Guid.Empty ? "" : "&productId=" + _productId.ToString("D");

        if (Can("catalog.view"))
        {
            await RefreshPacksAsync();
        }
        var result = await Api.ListAsync<BatchResponse>("batches", $"?page={_batchPage}" + filter);
        _batches = result.Data?.Items ?? [];
        _moreBatches = result.Data?.HasMore == true;
    }
    private async Task DocumentsAsync()
    {
        var result = await Api.ListAsync<StockDocumentResponse>("documents", $"?page={_documentPage}");
        _documents = result.Data?.Items ?? [];
        _moreDocuments = result.Data?.HasMore == true;
    }
    private async Task TransfersAsync()
    {
        var result = await Api.ListAsync<StockTransferResponse>("transfers", $"?page={_transferPage}");
        _transfers = result.Data?.Items ?? [];
        _moreTransfers = result.Data?.HasMore == true;
    }
    private async Task BalancesAsync()
    {
        if (_eligibleOnly && _locationId == Guid.Empty)
        {
            _message = "Choose a location for an eligibility preview.";
            return;
        }
        var filter = _locationId == Guid.Empty ? "" : "&locationId=" + _locationId.ToString("D");
        var result = await Api.ListAsync<BalanceResponse>("balances", $"?page={_balancePage}&eligibleOnly={_eligibleOnly.ToString().ToLowerInvariant()}" + filter);
        _balances = result.Data?.Items ?? [];
        _moreBalances = result.Data?.HasMore == true;

        if (!result.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "Could not load reconciliation.");
        }
    }
    private async Task MovementsAsync()
    {
        var filter = _locationId == Guid.Empty ? "" : "&locationId=" + _locationId.ToString("D");
        var result = await Api.ListAsync<MovementResponse>("movements", $"?page={_movementPage}" + filter);
        _movements = result.Data?.Items ?? [];
        _moreMovements = result.Data?.HasMore == true;
    }
    private async Task OwnerAsync()
    {
        await ChangeAsync("owners", new CreateLegalOwnerRequest(_ownerCode, _ownerName, _registration), "Legal owner saved.");
    }
    private async Task BindAsync()
    {
        await ChangeAsync($"branches/{_branchId:D}/owner", new BindBranchOwnerRequest(_ownerId, _zone), "Branch bound to its legal owner.");
    }
    private async Task IngredientAsync()
    {
        await ChangeAsync("ingredients", new CreateIngredientRequest(_ingredientCode, _ingredientName), "Ingredient saved.");
    }
    private async Task FormulationAsync()
    {
        await ChangeAsync("formulations", new CreateFormulationRequest(_formName, _dosageForm, _route, _release, _source, _sourceVersion, _permittedUse,
            _components.Select(item => new FormulationComponentRequest(item.IngredientId, item.Numerator, item.NumeratorUnit, item.Denominator, item.DenominatorUnit)).ToArray()), "Formulation saved. Another reviewer must verify it.");
    }
    private async Task ProductAsync()
    {
        await ChangeAsync("products", new CreateProductRequest(_sku, _productName, _category, _baseUnit, _category == "Medicine" ? _formulationId : null,
            _manufacturer, _productRegistration, _wholeContainer, _source, _sourceVersion, _permittedUse), "Product draft saved. Another reviewer must approve it.");
    }
    private async Task PackAsync()
    {
        var product = _products.FirstOrDefault(item => item.Id == _productId);

        if (product is null)
        {
            _message = "Select an approved product.";
            return;
        }
        await ChangeAsync("packs", new CreatePackRequest(product.Id, _packName, _unitsPerPack, product.BaseUnit, _barcode), "Pack saved.");
    }
    private async Task LocationAsync()
    {
        if (await ChangeAsync("locations", new CreateLocationRequest(_branchId, _locationCode, _locationName, _locationKind), $"Location {_locationCode.Trim().ToUpperInvariant()} saved."))
        {
            _locationCode = _locationName = "";
        }
    }
    private async Task BatchAsync()
    {
        if (!BatchUndated && !_expiry.HasValue)
        {
            _message = "Enter the verified expiry or select the approved undated option.";
            return;
        }

        if (await ChangeAsync("batches", new CreateBatchRequest(_ownerId, _productId, _lot, BatchUndated ? null : _expiry, BatchUndated), "Batch saved."))
        {
            BatchUndated = false;
        }
    }
    private async Task RestrictAsync(BatchResponse batch)
    {
        await ChangeAsync($"batches/{batch.Id:D}/restriction", new BatchRestrictionRequest(Guid.CreateVersion7(), !batch.IsBlocked, _restrictionReason), batch.IsBlocked ? "Batch released." : "Batch blocked.");
    }
    private async Task ApproveAsync(string resource, Guid id)
    {
        await ChangeAsync($"{resource}/{id:D}/" + (resource == "formulations" ? "verify" : "approve"), new ApprovalRequest(_evidence), resource == "formulations" ? "Formulation verified." : "Approved.");
    }
    private async Task StageAsync()
    {
        if (await ChangeAsync("documents", new CreateStockDocumentRequest(_documentOperation, _locationId, _kind, _reference, _reason,
            _lines.Select(item => new StockInputLine(item.BatchId, item.Quantity, item.PackId, item.BaseUnitCost)).ToArray(),
            _kind == "Adjustment" && !string.IsNullOrEmpty(_reasonCode) ? _reasonCode : null), "Stock document saved. Another approver must post it."))
        {
            _documentOperation = Guid.CreateVersion7();
        }
    }
    private async Task PostAsync(Guid id)
    {
        await ChangeAsync($"documents/{id:D}/post", new ApprovalRequest(_evidence), "Stock document posted.");
    }
    private async Task RejectAsync(string resource, Guid id)
    {
        await ChangeAsync($"{resource}/{id:D}/" + (resource == "documents" ? "reject" : "cancel"), new RejectStockWorkRequest(_reason), resource == "documents" ? "Stock document rejected." : "Cancelled.");
    }
    private async Task TransferAsync()
    {
        if (await ChangeAsync("transfers", new CreateStockTransferRequest(_transferOperation, _locationId, _destinationId, _reference,
            _transferLines.Select(item => new TransferQuantityLine(item.BatchId, item.Quantity)).ToArray()), "Transfer saved."))
        {
            _transferOperation = Guid.CreateVersion7();
        }
    }
    private async Task IssueAsync(Guid id)
    {
        if (_busy)
        {
            return;
        }
        _busy = true;

        try
        {
            var result = await Api.IssueAsync(id);

            if (result.IsSuccess)
            {
                await LoadCoreAsync();
            }
            else
            {
                _message = UserMessageSanitizer.Normalize(result.Message, "Transfer issue failed.");
            }
        }
        finally { _busy = false; }
    }
    private async Task ReceiveAsync()
    {
        if (await ChangeAsync($"transfers/{_receiveTransferId:D}/receive", new ReceiveStockTransferRequest(_receiveOperation, _receiveReference,
            _receiveLines.Select(item => new TransferQuantityLine(item.BatchId, item.Quantity)).ToArray(), _quarantineId), "Transfer received."))
        {
            _receiveOperation = Guid.CreateVersion7();
        }
    }
    private void SelectImport(InputFileChangeEventArgs args)
    {
        _importFile = args.File;
    }
    private async Task ImportAsync()
    {
        if (_importFile is null)
        {
            _message = "Choose a stock CSV file first.";
            return;
        }

        try
        {
            await using var stream = _importFile.OpenReadStream(65536);
            using var reader = new StreamReader(stream);
            var content = await reader.ReadToEndAsync();
            var rows = OpeningStockCsv.Read(new StringReader(content));

            if (await ChangeAsync("opening-import/preview", new PreviewOpeningImportRequest(_importOperation, _locationId, _reference, _reason, rows), "Opening stock import staged for review."))
            {
                _importOperation = Guid.CreateVersion7();
            }
        }
        catch (Exception error) when (error is FormatException or MalformedLineException or IOException)
        {
            // Import input and file failures are deliberately translated into fixed, task-specific messages.
            _message = error is FormatException ? UserMessageSanitizer.Normalize(error.Message, "Check the stock CSV format.") : "Could not read this CSV. Use a UTF-8 file of up to 64 KiB and 100 rows.";
        }
    }
    private string[] DocumentActions(StockDocumentResponse row)
    {
        if (row.CancelledAt.HasValue || row.PostedBy is not null)
        {
            return [];
        }
        var actions = new List<string>();

        if (Can("stock.approve") && !Mine(row.CreatedBy))
        {
            actions.Add("Post Reviewed Stock");
        }

        if (Can("stock.manage"))
        {
            actions.Add("Reject Draft");
        }
        return actions.ToArray();
    }
    private Task DocumentActionAsync(StockDocumentResponse row, string action)
    {
        return action == "Post Reviewed Stock" ? PostAsync(row.Id) : RejectAsync("documents", row.Id);
    }
    private string[] TransferActions(StockTransferResponse row)
    {
        if (row.CancelledAt.HasValue)
        {
            return [];
        }
        var actions = new List<string>();

        if (row.ApprovedBy is null && Can("stock.approve") && !Mine(row.CreatedBy))
        {
            actions.Add("Approve");
        }

        if (row.IssuedAt is null && row.ApprovedBy is not null && Can("stock.transfer"))
        {
            actions.Add("Issue Approved Stock");
            actions.Add("Dispatch Quantities");
        }

        if (row.IssuedAt is null && Can("stock.transfer"))
        {
            actions.Add("Cancel Draft");
        }

        if (row.IssuedAt.HasValue)
        {
            actions.Add("View Custody");
        }
        return actions.ToArray();
    }
    private Task TransferActionAsync(StockTransferResponse row, string action)
    {
        return action switch
        {
            "Approve" => ApproveAsync("transfers", row.Id),
            "Issue Approved Stock" => IssueAsync(row.Id),
            "Dispatch Quantities" or "View Custody" => ShowTransferCustodyAsync(row),
            _ => RejectAsync("transfers", row.Id)
        };
    }
    private async Task ScanAsync()
    {
        var result = await Api.ScanAsync(_scan);

        if (result.IsSuccess && result.Data is { } pack)
        {
            _productId = pack.ProductId;
            await ProductDetailsAsync();

            if (!_packs.Any(item => item.Id == pack.Id))
            {
                _packs = [pack, .. _packs];
            }
            _lines[0].PackId = pack.Id;
            _message = $"Pack selected: {pack.Name}, {pack.UnitsPerPack} {pack.BaseUnit} per pack.";
        }
        else
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "The barcode is unavailable.");
        }
    }
}
