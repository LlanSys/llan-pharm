using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private Guid _custodyTransfer, _shortageBatch;
    private readonly Dictionary<Guid, long> _dispatch = [];
    private Guid _dispatchOperation = Guid.CreateVersion7(), _reportOperation = Guid.CreateVersion7();
    private Guid _resolveOperation = Guid.CreateVersion7(), _resolveReport;
    private long _shortageQuantity;
    private string _shortageReference = "", _shortageReason = "", _resolutionEvidence = "";
    private int _reportPage;
    private bool _moreReports;
    private IReadOnlyList<TransferDiscrepancyResponse> _reports = [];
    private StockTransferResponse? SelectedCustody => _transfers.FirstOrDefault(x => x.Id == _custodyTransfer);

    private async Task ShowTransferCustodyAsync(StockTransferResponse row)
    {
        _custodyTransfer = row.Id;
        _dispatch.Clear();

        foreach (var line in row.Lines)
        {
            _dispatch[line.BatchId] = line.Quantity;
        }

        _shortageBatch = Guid.Empty;
        _shortageQuantity = 0;
        _shortageReference = "";
        _shortageReason = "";
        _resolutionEvidence = "";
        _resolveReport = Guid.Empty;
        _dispatchOperation = Guid.CreateVersion7();
        _reportOperation = Guid.CreateVersion7();
        _resolveOperation = Guid.CreateVersion7();
        _reportPage = 0;
        await ListDiscrepanciesAsync();
    }

    private async Task ListDiscrepanciesAsync()
    {
        var result = await Api.ListAsync<TransferDiscrepancyResponse>(
            $"transfers/{_custodyTransfer:D}/discrepancies", $"?page={_reportPage}");

        _reports = result.Data?.Items ?? [];
        _moreReports = result.Data?.HasMore == true;

        if (!result.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "Could not load the transfer's discrepancy history.");
        }
    }

    private async Task DispatchQuantitiesAsync()
    {
        var lines = _dispatch.Where(x => x.Value > 0).Select(x => new TransferQuantityLine(x.Key, x.Value)).ToArray();

        if (await ChangeAsync($"transfers/{_custodyTransfer:D}/dispatch", new DispatchStockTransferRequest(_dispatchOperation, lines)))
        {
            await ListDiscrepanciesAsync();
        }
    }

    private async Task ReportShortageAsync()
    {
        var request = new ReportTransferDiscrepancyRequest(_reportOperation, _shortageBatch, _shortageQuantity,
            _shortageReference, _shortageReason);

        if (await ChangeAsync($"transfers/{_custodyTransfer:D}/discrepancies", request))
        {
            _reportOperation = Guid.CreateVersion7();
            _shortageBatch = Guid.Empty;
            _shortageQuantity = 0;
            _shortageReference = "";
            _shortageReason = "";
            _reportPage = 0;
            await ListDiscrepanciesAsync();
        }
    }

    private void ChooseReport(Guid report)
    {
        _resolveReport = report;
        _resolveOperation = Guid.CreateVersion7();
        _resolutionEvidence = "";
    }

    private async Task ResolveShortageAsync(bool confirmLoss)
    {
        var route = $"transfers/{_custodyTransfer:D}/discrepancies/{_resolveReport:D}/review";

        if (await ChangeAsync(route, new ReviewTransferDiscrepancyRequest(_resolveOperation, confirmLoss, _resolutionEvidence)))
        {
            ChooseReport(Guid.Empty);
            await ListDiscrepanciesAsync();
        }
    }
}
