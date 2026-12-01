using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private BatchResponse? _recallBatch;
    private RecallBatchRequest? _recallAttempt;
    private string _recallReference = "", _recallReason = "";
    private bool _confirmRecall;

    private bool CanRecordRecall => _confirmRecall && _recallBatch is { ProductSku: not null, OwnerCode: not null }
        && !string.IsNullOrWhiteSpace(_recallReference) && !string.IsNullOrWhiteSpace(_recallReason);

    private Task BatchActionAsync(BatchResponse batch, string action)
    {
        if (action != "Record Recall")
        {
            return RestrictAsync(batch);
        }

        CloseRecall();
        _recallBatch = batch;
        return Task.CompletedTask;
    }

    private void CloseRecall()
    {
        _recallBatch = null;
        _recallAttempt = null;
        _recallReference = _recallReason = "";
        _confirmRecall = false;
    }

    private async Task RecallAsync()
    {
        if (!CanRecordRecall || _recallBatch is not { } batch || !Can("stock.approve"))
        {
            return;
        }

        var request = new RecallBatchRequest(Guid.Empty, _recallReference.Trim(), _recallReason.Trim());

        if (_recallAttempt is null || (_recallAttempt with { OperationId = Guid.Empty }) != request)
        {
            _recallAttempt = request with { OperationId = Guid.CreateVersion7() };
        }

        if (await ChangeAsync($"batches/{batch.Id:D}/recall", _recallAttempt))
        {
            CloseRecall();
            _message = "Recall recorded.";
        }
    }
}
