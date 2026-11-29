using LP.UI.Till.Features.Offline.Readiness.Contracts.Interfaces;
using LP.UI.Till.Features.Offline.Readiness.Models;
using Microsoft.JSInterop;

namespace LP.UI.Till.Features.Offline.Readiness.Services;

internal sealed class BrowserTillReadinessStore(IJSRuntime javascript) : ITillReadinessStore, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private IJSObjectReference? _enrollmentModule;

    public async ValueTask<TillReadiness> PairAsync(string code, CancellationToken cancellationToken = default)
    {
        _enrollmentModule ??= await javascript.InvokeAsync<IJSObjectReference>("import", cancellationToken,
            "./js/offline/enrollment-client.js").ConfigureAwait(true);

        return await _enrollmentModule.InvokeAsync<TillReadiness>("pairTill", cancellationToken, code).ConfigureAwait(true);
    }

    public async ValueTask<TillReadiness> ReadAsync(CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync(cancellationToken).ConfigureAwait(true);
        return await module.InvokeAsync<TillReadiness>("readReadiness", cancellationToken).ConfigureAwait(true);
    }

    public async ValueTask<TillReadiness> RequestPersistenceAsync(CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync(cancellationToken).ConfigureAwait(true);
        return await module.InvokeAsync<TillReadiness>("requestPersistence", cancellationToken).ConfigureAwait(true);
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync(CancellationToken cancellationToken)
    {
        _module ??= await javascript.InvokeAsync<IJSObjectReference>(
            "import", cancellationToken, "./js/offline/till-store.js").ConfigureAwait(true);

        return _module;
    }

    public async ValueTask DisposeAsync()
    {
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
