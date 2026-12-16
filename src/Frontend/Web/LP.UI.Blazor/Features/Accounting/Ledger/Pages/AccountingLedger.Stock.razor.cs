using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Pages;

/// <summary>Stock postings (the queue and its exceptions), the stock valuation report and write-downs.</summary>
public partial class AccountingLedger
{
    private string _stockStatus = StockPostingStatuses.Open;
    private int _stockPage;
    private bool _moreStock;
    private IReadOnlyList<StockPostingResponse> _stockPostings = [];
    private Guid? _costItemId;
    private Guid _costProductId;
    private decimal _unitCost;

    private Guid? _valuationBranchId;
    private StockValuationResponse? _valuation;

    private IReadOnlyList<WriteDownResponse> _writeDowns = [];
    private bool _writingDown;
    private Guid _writeDownBranchId;
    private Guid _writeDownProductId;
    private decimal _writeDownAmount;
    private DateTime? _writeDownDate;
    private string _writeDownReason = "";

    private async Task LoadStockPostingsAsync()
    {
        var page = await Api.GetAsync<LedgerPage<StockPostingResponse>>(
            $"books/{_bookId:D}/stock-postings?status={Uri.EscapeDataString(_stockStatus)}&page={_stockPage}", _lifetime.Token);

        if (Accept(page))
        {
            _stockPostings = page.Data!.Items;
            _moreStock = page.Data.HasMore;
        }
    }

    private async Task StockStatusAsync(string status)
    {
        _stockStatus = status;
        _stockPage = 0;
        await RunAsync(LoadStockPostingsAsync);
    }

    private async Task StockPageAsync(int step)
    {
        _stockPage = Math.Max(0, _stockPage + step);
        await RunAsync(LoadStockPostingsAsync);
    }

    private async Task ProcessStockAsync()
    {
        await RunAsync(async () =>
        {
            var run = await Api.PostForAsync<StockPostingRunResponse>("stock-postings/process", null, _lifetime.Token);

            if (!Accept(run))
            {
                return;
            }

            var result = run.Data!;
            _message = $"{result.Received} new stock occurrence(s) received: {result.Posted} posted, {result.Ignored} ignored by policy, "
                + $"{result.Failed} failed, {result.Waiting} waiting behind an exception.";

            await LoadStockPostingsAsync();
        });
    }

    private void StartCost(StockPostingResponse item, StockPostingLineResponse line)
    {
        _costItemId = item.Id;
        _costProductId = line.ProductId;
        _unitCost = 0m;
    }

    private async Task SupplyCostAsync()
    {
        if (_costItemId is not { } itemId)
        {
            return;
        }

        await WriteAsync(() => Api.PostAsync($"stock-postings/{itemId:D}/unit-cost", new SupplyStockCostRequest(_costProductId, _unitCost), _lifetime.Token),
            "The unit cost is recorded. Process the queue to post it.", async _ =>
            {
                _costItemId = null;
                await LoadStockPostingsAsync();
            });
    }

    private async Task LoadValuationAsync()
    {
        var branch = _valuationBranchId is { } id ? $"?branchId={id:D}" : "";
        var valuation = await Api.GetAsync<StockValuationResponse>($"books/{_bookId:D}/stock-valuation{branch}", _lifetime.Token);

        if (Accept(valuation))
        {
            _valuation = valuation.Data;
        }
    }

    private async Task LoadWriteDownsAsync()
    {
        var rows = await Api.GetAsync<IReadOnlyList<WriteDownResponse>>($"books/{_bookId:D}/write-downs", _lifetime.Token);
        var valuation = await Api.GetAsync<StockValuationResponse>($"books/{_bookId:D}/stock-valuation", _lifetime.Token);

        if (Accept(rows) && Accept(valuation))
        {
            _writeDowns = rows.Data ?? [];
            _valuation ??= valuation.Data;
        }
    }

    private void StartWriteDown()
    {
        _writingDown = true;
        _writeDownBranchId = _branches.FirstOrDefault()?.Id ?? Guid.Empty;
        _writeDownProductId = Guid.Empty;
        _writeDownAmount = 0m;
        _writeDownDate = Today;
        _writeDownReason = "";
    }

    private async Task CreateWriteDownAsync()
    {
        var request = new CreateWriteDownRequest(_bookId, _writeDownBranchId, _writeDownProductId, _writeDownAmount,
            DateOnly.FromDateTime(_writeDownDate ?? Today), _writeDownReason.Trim());

        await WriteAsync(() => Api.PostAsync("write-downs", request, _lifetime.Token),
            "The write-down is prepared. Someone else posts it.", async _ =>
            {
                _writingDown = false;
                await LoadWriteDownsAsync();
            });
    }

    private async Task PostWriteDownAsync(WriteDownResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"write-downs/{row.Id:D}/post", null, _lifetime.Token),
            "The write-down is posted. The product's value and average cost are lower.", async _ =>
            {
                _valuation = null;
                await LoadWriteDownsAsync();
            });
    }

    private async Task DiscardWriteDownAsync(WriteDownResponse row)
    {
        await WriteAsync(() => Api.PostAsync($"write-downs/{row.Id:D}/discard", null, _lifetime.Token),
            "The draft write-down is discarded.", async _ => await LoadWriteDownsAsync());
    }

    private bool IsMine(WriteDownResponse row)
    {
        return string.Equals(row.CreatedBy, AuthSession.CurrentUser?.AppUserId, StringComparison.Ordinal);
    }

    private static string KindLabel(string kind)
    {
        return kind switch
        {
            "OpeningStock" => "Opening stock",
            "StockReceipt" => "Stock receipt",
            "StockAdjustment" => "Adjustment",
            "StocktakeVariance" => "Stocktake",
            "TransferIssued" => "Transfer issued",
            "TransferReceived" => "Transfer received",
            "TransferLoss" => "Lost in transit",
            "OfflineConsumption" => "Offline consumption",
            "SaleCost" => "Cost of sale",
            "SaleReturnCost" => "Returned to stock",
            _ => kind
        };
    }

    private static string Quantity(long delta, string unit)
    {
        return (delta > 0 ? "+" : "") + delta.ToString("N0", Culture) + " " + unit;
    }

    private static string Cost(decimal? cost)
    {
        return cost is null ? "" : cost.Value.ToString("N4", Culture);
    }
}
