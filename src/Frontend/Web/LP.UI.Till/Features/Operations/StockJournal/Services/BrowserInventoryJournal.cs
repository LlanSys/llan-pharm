using LP.UI.Till.Features.Operations.StockJournal.Models;
using LP.UI.Till.Features.Operations.StockJournal.Contracts.Interfaces;
using Microsoft.JSInterop;
namespace LP.UI.Till.Features.Operations.StockJournal.Services;

internal sealed class BrowserInventoryJournal(IJSRuntime javascript, TimeProvider clock) : ITillInventoryJournal, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private async ValueTask<IJSObjectReference> Module(CancellationToken ct)
    {
        _module ??= await javascript.InvokeAsync<IJSObjectReference>("import", ct, "./js/offline/inventory-journal.js").ConfigureAwait(true);
        return _module;
    }
    public async ValueTask<TillInventoryStatus> ReadAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("readInventory", ct, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> RefreshAsync(int page, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("refreshInventory", ct, page, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> PrepareStaffAsync(string passphrase, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("prepareStaffKey", ct, passphrase, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> RenewStaffAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("renewStaffKey", ct, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> ImportStaffAsync(string envelope, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("importStaffAuthority", ct, envelope, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> UnlockAsync(Guid authorityId, string passphrase, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("unlockStaff", ct, authorityId, passphrase, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> LockAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("lockStaff", ct, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> SyncAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("syncInventory", ct, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> InspectConnectedAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("inspectConnectedInventory", ct,
            clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }

    public async ValueTask<TillInventoryStatus> FreezeAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("freezeInventory", ct, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<TillInventoryStatus> ConsumeAsync(Guid operationId, string reference, Guid productId, IReadOnlyList<TillInventoryLine> lines, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<TillInventoryStatus>("commitFefoInventoryUse", ct, operationId, reference, productId, lines, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask WatchAsync(object reference, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        await module.InvokeVoidAsync("watchInventoryOnline", ct, reference).ConfigureAwait(true);
    }
    public async ValueTask StopWatchingAsync()
    {
        if (_module is not null)
        {
            await _module.InvokeVoidAsync("stopInventoryOnline").ConfigureAwait(true);
        }
    }
    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync().ConfigureAwait(true);
        }
    }
}
