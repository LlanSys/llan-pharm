using System.Globalization;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private Guid _countLocation, _countBatch;
    private string _countReference = "", _countEvidence = "";
    private int _countPage, _countBatchPage;
    private bool _moreCounts, _moreCountBatches;
    private IReadOnlyList<StocktakeSummary> _counts = [];
    private IReadOnlyList<BatchResponse> _countBatches = [];
    private readonly Dictionary<Guid, BatchResponse> _countScope = [];
    private readonly Dictionary<Guid, long?> _countObserved = [];
    private readonly Dictionary<Guid, string> _countReasons = [];
    private StocktakeResponse? _stocktake;
    private Guid _countStartOperation = Guid.CreateVersion7();
    private Guid _countCheckpointOperation = Guid.CreateVersion7();
    private Guid _countSubmitOperation = Guid.CreateVersion7();
    private Guid _countReviewOperation = Guid.CreateVersion7();

    private async Task SelectCountLocationAsync()
    {
        _stocktake = null;
        _countScope.Clear();
        _countReference = "";
        _countStartOperation = Guid.CreateVersion7();
        _countBatch = Guid.Empty;
        _countPage = 0;
        _countBatchPage = 0;
        await ListStocktakesAsync();
        await ListCountBatchesAsync();
    }

    private async Task ListStocktakesAsync()
    {
        _counts = [];
        _moreCounts = false;

        if (_countLocation != Guid.Empty)
        {
            var result = await Api.ListAsync<StocktakeSummary>("stocktakes", $"?locationId={_countLocation:D}&page={_countPage}");
            _counts = result.Data?.Items ?? [];
            _moreCounts = result.Data?.HasMore == true;

            if (!result.IsSuccess)
            {
                _message = UserMessageSanitizer.Normalize(result.Message, "Could not load the location's stocktakes.");
            }
        }
    }

    private async Task ListCountBatchesAsync()
    {
        _countBatches = [];
        _moreCountBatches = false;
        _countBatch = Guid.Empty;

        if (Can("stock.manage") && _locations.FirstOrDefault(x => x.Id == _countLocation) is { } location)
        {
            var result = await Api.ListAsync<BatchResponse>("batches", $"?legalOwnerId={location.LegalOwnerId:D}&page={_countBatchPage}");
            _countBatches = result.Data?.Items ?? [];
            _moreCountBatches = result.Data?.HasMore == true;

            if (!result.IsSuccess)
            {
                _message = UserMessageSanitizer.Normalize(result.Message, "Could not load batches belonging to this location's legal owner.");
            }
        }
    }

    private void AddCountBatch()
    {
        if (_countScope.Count < 100 && _countBatches.FirstOrDefault(x => x.Id == _countBatch) is { } batch)
        {
            _countScope.TryAdd(batch.Id, batch);
            _countBatch = Guid.Empty;
        }
    }

    private async Task StartStocktakeAsync()
    {
        var operation = _countStartOperation;

        if (await ChangeAsync("stocktakes", new StartStocktakeRequest(operation, _countLocation, _countReference,
            _countScope.Keys.ToArray())))
        {
            _countScope.Clear();
            _countReference = "";
            _countStartOperation = Guid.CreateVersion7();
            _countPage = 0;
            await ListStocktakesAsync();
            await OpenStocktakeAsync(operation);
        }
    }

    private async Task OpenStocktakeAsync(Guid id)
    {
        var result = await Api.GetAsync<StocktakeResponse>($"stocktakes/{id:D}");

        if (!result.IsSuccess || result.Data is not { } stocktake)
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "Could not load the selected stocktake.");
            return;
        }

        _stocktake = stocktake;
        _countObserved.Clear();
        _countReasons.Clear();
        _countEvidence = "";
        _countCheckpointOperation = Guid.CreateVersion7();
        _countSubmitOperation = Guid.CreateVersion7();
        _countReviewOperation = Guid.CreateVersion7();

        foreach (var line in stocktake.Lines)
        {
            _countObserved[line.BatchId] = null;
            _countReasons[line.BatchId] = "";
        }
    }

    private async Task RefreshCountCheckpointAsync()
    {
        if (_stocktake is { } stocktake && await ChangeAsync($"stocktakes/{stocktake.Summary.Id:D}/checkpoint",
            new StocktakeCheckpointRequest(_countCheckpointOperation, stocktake.CheckpointId)))
        {
            await OpenStocktakeAsync(stocktake.Summary.Id);
        }
    }

    private async Task SubmitCountAsync()
    {
        if (_stocktake is { } stocktake && _countObserved.Values.All(x => x.HasValue))
        {
            var lines = stocktake.Lines.Select(x => new CountedStocktakeLine(x.BatchId,
                _countObserved[x.BatchId].GetValueOrDefault())).ToArray();

            if (await ChangeAsync($"stocktakes/{stocktake.Summary.Id:D}/submit",
                new SubmitStocktakeRequest(_countSubmitOperation, stocktake.CheckpointId, lines)))
            {
                await ListStocktakesAsync();
                await OpenStocktakeAsync(stocktake.Summary.Id);
            }
        }
    }

    private async Task ReviewCountAsync(bool approve)
    {
        if (_stocktake is { } stocktake)
        {
            var reasons = approve ? stocktake.Lines.Where(x => x.Variance is not null and not 0)
                .Select(x => new StocktakeVarianceReason(x.BatchId, _countReasons[x.BatchId])).ToArray() : null;

            if (await ChangeAsync($"stocktakes/{stocktake.Summary.Id:D}/review",
                new ReviewStocktakeRequest(_countReviewOperation, approve, _countEvidence, reasons)))
            {
                await ListStocktakesAsync();
                await OpenStocktakeAsync(stocktake.Summary.Id);
            }
        }
    }

    private static string CountStatus(StocktakeSummary summary)
    {
        return summary.Approved switch
        {
            true => "Approved",
            false => "Closed without adjustment",
            _ => summary.SubmittedAt.HasValue ? "Awaiting review" : "Blind count open"
        };
    }

    private static string InventoryTime(DateTimeOffset instant)
    {
        return instant.ToUniversalTime().ToString("dd MMM yyyy, HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
    }
}
