using LP.UI.Till.Features.Offline.Readiness.Models;
using LP.UI.Till.Features.Offline.Readiness.Services;
using Microsoft.JSInterop;

namespace LP.UI.Till.Features.Offline.Readiness.Pages;

public partial class StorageReadiness
{
    private TillReadiness? _readiness;
    private bool _busy;
    private string? _error;
    private string _pairingCode = "";

    private async Task PairAsync()
    {
        _busy = true;
        _error = null;

        try
        {
            _readiness = await TillStore.PairAsync(_pairingCode).ConfigureAwait(true);
            _pairingCode = "";
        }
        catch (JSException)
        {
            // Pairing errors can contain ceremony material from browser APIs. Show a fixed message without logging it.
            _error = "Registration could not finish. Check your connection and code with your administrator, then retry in this browser profile.";
        }
        finally
        {
            _busy = false;
        }
    }

    private string StorageLabel => _readiness is null
        ? "Checking…"
        : _readiness.StorageAvailable ? "Available" : "Unavailable";

    private string PersistenceLabel => _readiness is null
        ? "Checking…"
        : _readiness.PersistentStorage ? "Granted" : "Not granted";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await CheckAsync().ConfigureAwait(true);
            StateHasChanged();
        }
    }

    private Task CheckAsync()
    {
        return RefreshAsync(false);
    }

    private Task ProtectStorageAsync()
    {
        return RefreshAsync(true);
    }

    private async Task RefreshAsync(bool requestPersistence)
    {
        _busy = true;
        _error = null;

        try
        {
            _readiness = requestPersistence
                ? await TillStore.RequestPersistenceAsync().ConfigureAwait(true)
                : await TillStore.ReadAsync().ConfigureAwait(true);
        }
        catch (JSException exception)
        {
            TillReadinessLog.StorageCheckFailed(Logger, exception);
            _error = "Local storage could not be checked. Keep this window open and contact your branch administrator.";
        }
        finally
        {
            _busy = false;
        }
    }
}
