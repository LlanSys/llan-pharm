using LP.UI.Till.Features.Offline.Readiness.Contracts.Interfaces;
using LP.UI.Till.Features.Offline.Readiness.Models;
using Microsoft.JSInterop;

namespace LP.UI.Till.Features.Offline.Readiness.Services;

internal sealed class BrowserTillReadinessStore(IJSRuntime javascript) : ITillReadinessStore, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private IJSObjectReference? _enrollmentModule;
    private IJSObjectReference? _inventoryModule;
    private async ValueTask<TillReadiness> IncludeInventoryPendingAsync(TillReadiness value, CancellationToken ct)
    {
        if (!value.Registered)
        {
            return value;
        }

        _inventoryModule ??= await javascript.InvokeAsync<IJSObjectReference>("import", ct, "./js/offline/inventory-journal.js").ConfigureAwait(true);
        var pending = await _inventoryModule.InvokeAsync<int>("inventoryPendingForCurrentTill", ct).ConfigureAwait(true);
        return value with
        {
            PendingOperations = value.PendingOperations + pending
        };
    }

    public async ValueTask<TillReadiness> PairAsync(string code, CancellationToken cancellationToken = default)
    {
        _enrollmentModule ??= await javascript.InvokeAsync<IJSObjectReference>("import", cancellationToken,
            "./js/offline/enrollment-client.js").ConfigureAwait(true);

        return await IncludeInventoryPendingAsync(await _enrollmentModule.InvokeAsync<TillReadiness>("pairTill", cancellationToken, code).ConfigureAwait(true), cancellationToken).ConfigureAwait(true);
    }

    public async ValueTask<TillReadiness> ReadAsync(CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync(cancellationToken).ConfigureAwait(true);
        return await IncludeInventoryPendingAsync(await module.InvokeAsync<TillReadiness>("readReadiness", cancellationToken).ConfigureAwait(true), cancellationToken).ConfigureAwait(true);
    }

    public async ValueTask<TillReadiness> RequestPersistenceAsync(CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync(cancellationToken).ConfigureAwait(true);
        return await IncludeInventoryPendingAsync(await module.InvokeAsync<TillReadiness>("requestPersistence", cancellationToken).ConfigureAwait(true), cancellationToken).ConfigureAwait(true);
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync(CancellationToken cancellationToken)
    {
        _module ??= await javascript.InvokeAsync<IJSObjectReference>(
            "import", cancellationToken, "./js/offline/till-store.js").ConfigureAwait(true);

        return _module;
    }

    public async ValueTask DisposeAsync()
    {
        if (_inventoryModule is not null)
        {
            await _inventoryModule.DisposeAsync().ConfigureAwait(true);
        }

        if (_enrollmentModule is not null)
        {
            await _enrollmentModule.DisposeAsync().ConfigureAwait(true);
        }

        if (_module is not null)
        {
            await _module.DisposeAsync().ConfigureAwait(true);
        }
    }
}
