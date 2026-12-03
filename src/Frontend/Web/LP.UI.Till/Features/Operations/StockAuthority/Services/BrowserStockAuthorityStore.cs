using LP.UI.Till.Features.Operations.StockAuthority.Contracts.Interfaces;
using LP.UI.Till.Features.Operations.StockAuthority.Models;
using Microsoft.JSInterop;
namespace LP.UI.Till.Features.Operations.StockAuthority.Services;

internal sealed class BrowserStockAuthorityStore(IJSRuntime javascript, TimeProvider clock) : ITillStockAuthorityStore, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private async ValueTask<IJSObjectReference> Module(CancellationToken ct)
    {
        _module ??= await javascript.InvokeAsync<IJSObjectReference>("import", ct, "./js/offline/stock-authority-client.js").ConfigureAwait(true);
        return _module;
    }
    public async ValueTask<StockAuthorityStatus> ReadAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<StockAuthorityStatus>("readStockAllocations", ct,
            clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<StockAuthorityStatus> RefreshAsync(int page, CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<StockAuthorityStatus>("refreshStockAllocations", ct,
            page, clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask<StockAuthorityStatus> PrepareUnusedReturnAsync(CancellationToken ct = default)
    {
        var module = await Module(ct).ConfigureAwait(true);
        return await module.InvokeAsync<StockAuthorityStatus>("prepareUnusedBudgetReturn", ct,
            Guid.CreateVersion7(), clock.GetUtcNow().ToUnixTimeMilliseconds()).ConfigureAwait(true);
    }
    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync().ConfigureAwait(true);
        }
    }
}
