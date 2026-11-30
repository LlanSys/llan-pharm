using System.Globalization;
using LP.UI.Till.Features.Operations.StockAuthority.Models;
using LP.UI.Till.Features.Offline.Readiness.Models;
using LP.UI.Till.Features.Offline.Readiness.Services;
using Microsoft.JSInterop;

namespace LP.UI.Till.Features.Offline.Readiness.Pages;

public partial class StorageReadiness
{
    private StockAuthorityStatus? _authority;
    private static string AuthorityTime(string? value)
    {
        if (value is null)
        {
            return "None";
        }
        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed.ToUniversalTime().ToString("dd MMM yyyy HH:mm 'UTC'", CultureInfo.InvariantCulture) : "Unavailable";
    }
    private static string AuthorityState(string state)
    {
        return state switch
        {
            "Returned" => "Returned — Reservation Released",
            "Frozen" => "Frozen — Return Pending",
            "Issued" => "Reserved",
            "ExpiredHeld" => "Expired — Stock Held",
            "RevokedHeld" => "Revoked — Stock Held",
            "RestrictedHeld" => "Restricted — Stock Held",
            "Blocked" => "Access Blocked — Stock Held",
            _ => "Unavailable"
        };
    }
    private async Task PrepareUnusedReturnAsync()
    {
        if (_busy)
        {
            return;
        }
        _busy = true;
        _error = null;

        try
        {
            _authority = await AuthorityStore.PrepareUnusedReturnAsync().ConfigureAwait(true);
        }
        catch (JSException)
        {
            // Keep the source frozen on an uncertain handoff. Never log its signed proof.
            try
            {
                _authority = await AuthorityStore.ReadAsync().ConfigureAwait(true);
            }
            catch (JSException)
            {
                // A damaged cache also fails closed; preserve its durable evidence for review.
                _authority = null;
            }
            _error = "The unused return could not be prepared. Download all allocation pages first. Local activity requires reconciliation; a frozen handoff can be renewed when connected.";
        }
        finally
        {
            _busy = false;
        }
    }
    private async Task ReadAuthorityAsync()
    {
        await AuthorityAsync(null);
    }
    private async Task RefreshAuthorityAsync(int page)
    {
        await AuthorityAsync(page);
    }
    private async Task AuthorityAsync(int? page)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        _error = null;

        try
        {
            _authority = page.HasValue ? await AuthorityStore.RefreshAsync(page.Value) : await AuthorityStore.ReadAsync();
        }
        catch (JSException)
        {
            // Ceremony failures are translated without exposing proof material or a signing key.
            _error = "Allocations could not be verified. Check your connection and device clock, then contact your administrator if this continues.";
        }
        finally { _busy = false; }
    }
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
