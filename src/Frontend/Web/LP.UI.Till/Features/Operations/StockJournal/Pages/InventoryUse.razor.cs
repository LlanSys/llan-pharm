using LP.UI.Till.Features.Operations.StockJournal.Models;
using Microsoft.JSInterop;
namespace LP.UI.Till.Features.Operations.StockJournal.Pages;

public partial class InventoryUse
{
    private TillInventoryStatus? _status;
    private bool _busy = true;
    private string? _error;
    private string _newPassphrase = "", _passphrase = "", _staffResponse = "", _reference = "";
    private Guid _authorityId, _productId, _operationId = Guid.CreateVersion7();
    private long _quantity = 1;
    private readonly CancellationTokenSource _stop = new();
    private Task? _polling;
    private DotNetObjectReference<InventoryUse>? _referenceHandle;
    private DateTimeOffset _retryAfter;
    private int _failures;
    private bool _reconnectPending;
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _referenceHandle = DotNetObjectReference.Create(this);
        await Journal.WatchAsync(_referenceHandle, _stop.Token);
        _busy = false;
        await ReadAsync();
        await AutomaticSyncAsync();
        _polling = PollAsync(_stop.Token);
        StateHasChanged();
    }
    private async Task RunAsync(Func<ValueTask<TillInventoryStatus>> action, string failure)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        _error = null;
        StateHasChanged();

        try
        {
            _status = await action();
            _failures = 0;
            _retryAfter = default;
        }
        catch (JSException)
        {
            // Proofs and passphrases must never be logged or shown through raw JS errors.
            _error = failure;
            _failures = Math.Min(_failures + 1, 4);
            _retryAfter = Clock.GetUtcNow().AddSeconds(Math.Min(300, 30 * (1 << _failures)));

            try
            {
                _status = await Journal.ReadAsync(_stop.Token);
            }
            catch (JSException) { /* No readable journal is an expected setup state. */ }
        }
        finally
        {
            _busy = false;

            if (_reconnectPending && !_stop.IsCancellationRequested)
            {
                _reconnectPending = false;
                _retryAfter = default;
                await AutomaticSyncAsync();
            }
            StateHasChanged();
        }
    }
    private Task ReadAsync()
    {
        return RunAsync(() => Journal.ReadAsync(_stop.Token), "Refresh signed inventory rights after registering this till. Keep existing local data if a journal cannot be read.");
    }

    private Task RefreshAsync(int page)
    {
        return RunAsync(() => Journal.RefreshAsync(page, _stop.Token), "Inventory rights could not refresh. Check connectivity, wait if rate limited, then retry. Existing work is retained.");
    }

    private async Task PrepareAsync()
    {
        try
        {
            await RunAsync(() => Journal.PrepareStaffAsync(_newPassphrase, _stop.Token), "Staff key preparation failed. Use a twelve-character or longer passphrase and a connected open inventory shift.");
        }
        finally { _newPassphrase = ""; }
    }
    private Task RenewAsync()
    {
        return RunAsync(() => Journal.RenewStaffAsync(_stop.Token), "The handoff could not renew. Reconnect and check your pending staff key.");
    }

    private async Task ImportAsync()
    {
        await RunAsync(() => Journal.ImportStaffAsync(_staffResponse, _stop.Token), "Staff access could not be verified. Copy the signed response for this till's prepared key.");

        if (_error is null)
        {
            _staffResponse = "";
        }
    }
    private async Task UnlockAsync()
    {
        try
        {
            await RunAsync(() => Journal.UnlockAsync(_authorityId, _passphrase, _stop.Token), "Staff access could not unlock. Check your account and passphrase; expired, revoked or temporarily locked access cannot start new work.");
        }
        finally { _passphrase = ""; }
    }
    private Task LockAsync()
    {
        return RunAsync(() => Journal.LockAsync(_stop.Token), "Staff access could not be locked. Close this window and retain its data.");
    }

    private Task SyncAsync()
    {
        return RunAsync(() => Journal.SyncAsync(_stop.Token), "Inventory synchronization could not finish. Completed work remains saved. Retry a temporary outage; request review for a blocked journal.");
    }

    private Task FreezeAsync()
    {
        return RunAsync(() => Journal.FreezeAsync(_stop.Token), "The shift could not freeze. Download every allocation page and check saved work before retrying.");
    }

    private IReadOnlyList<Pick> Picks()
    {
        if (_quantity is < 1 or > 1_000_000_000)
        {
            return [];
        }

        var remaining = _quantity;
        var picks = new List<Pick>();
        var grants = (_status?.Grants ?? []).Where(x => x.ProductId == _productId && x.CanUse)
            .OrderBy(x => x.ExpiryDate is null).ThenBy(x => x.ExpiryDate).ThenBy(x => x.Id.ToString("D"), StringComparer.Ordinal);

        foreach (var grant in grants)
        {
            var quantity = Math.Min(remaining, grant.Remaining) / grant.SupplyIncrement * grant.SupplyIncrement;

            if (quantity == 0)
            {
                continue;
            }

            picks.Add(new Pick(grant, quantity));
            remaining -= quantity;

            if (remaining == 0)
            {
                return picks;
            }

            if (picks.Count == 20)
            {
                break;
            }
        }

        return [];
    }

    private async Task ConsumeAsync(IReadOnlyList<Pick> picks)
    {
        var lines = picks.Select(pick => new TillInventoryLine(pick.Grant.Id, pick.Quantity)).ToArray();
        await RunAsync(() => Journal.ConsumeAsync(_operationId, _reference, _productId, lines, _stop.Token), "Inventory use was not confirmed. Check saved entries before retrying, then unlock current staff access and verify the remaining quantity.");

        if (_error is null)
        {
            _operationId = Guid.CreateVersion7();
            _reference = "";
        }
    }
    [JSInvokable]
    public async Task InventoryConnected()
    {
        if (_busy)
        {
            _reconnectPending = true;
            return;
        }
        _reconnectPending = false;
        _retryAfter = default;
        await AutomaticSyncAsync();
        StateHasChanged();
    }
    private Task AutomaticSyncAsync()
    {
        if (_busy || _status is not { Blocked: false, Settled: false } state || Clock.GetUtcNow() < _retryAfter)
        {
            return Task.CompletedTask;
        }

        return state.Pending > 0 || state.Frozen ? SyncAsync()
            : RunAsync(() => Journal.InspectConnectedAsync(_stop.Token), "Current stock status could not refresh. Retry when connected.");
    }

    private async Task PollAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30), Clock);

        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                await InvokeAsync(async () => { await AutomaticSyncAsync(); StateHasChanged(); });
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { /* Page disposal ends foreground work. */ }
    }
    private sealed record Pick(TillInventoryGrant Grant, long Quantity);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();

        if (_polling is not null)
        {
            await _polling;
        }

        await Journal.StopWatchingAsync();
        _referenceHandle?.Dispose();
        _stop.Dispose();
    }
}
