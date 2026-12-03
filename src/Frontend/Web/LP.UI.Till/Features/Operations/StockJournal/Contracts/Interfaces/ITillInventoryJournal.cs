using LP.UI.Till.Features.Operations.StockJournal.Models;
namespace LP.UI.Till.Features.Operations.StockJournal.Contracts.Interfaces;

internal interface ITillInventoryJournal
{
    ValueTask<TillInventoryStatus> ReadAsync(CancellationToken ct = default);
    ValueTask<TillInventoryStatus> RefreshAsync(int page, CancellationToken ct = default);
    ValueTask<TillInventoryStatus> PrepareStaffAsync(string passphrase, CancellationToken ct = default);
    ValueTask<TillInventoryStatus> RenewStaffAsync(CancellationToken ct = default);
    ValueTask<TillInventoryStatus> ImportStaffAsync(string envelope, CancellationToken ct = default);
    ValueTask<TillInventoryStatus> UnlockAsync(Guid authorityId, string passphrase, CancellationToken ct = default);
    ValueTask<TillInventoryStatus> LockAsync(CancellationToken ct = default);
    ValueTask<TillInventoryStatus> SyncAsync(CancellationToken ct = default);
    ValueTask<TillInventoryStatus> InspectConnectedAsync(CancellationToken ct = default);
    ValueTask<TillInventoryStatus> FreezeAsync(CancellationToken ct = default);
    ValueTask<TillInventoryStatus> ConsumeAsync(Guid operationId, string reference, Guid productId, IReadOnlyList<TillInventoryLine> lines, CancellationToken ct = default);
    ValueTask WatchAsync(object reference, CancellationToken ct = default);
    ValueTask StopWatchingAsync();
}
