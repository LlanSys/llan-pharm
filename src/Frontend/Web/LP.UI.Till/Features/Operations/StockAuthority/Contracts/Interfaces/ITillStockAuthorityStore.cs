using LP.UI.Till.Features.Operations.StockAuthority.Models;
namespace LP.UI.Till.Features.Operations.StockAuthority.Contracts.Interfaces;

internal interface ITillStockAuthorityStore
{
    ValueTask<StockAuthorityStatus> ReadAsync(CancellationToken ct = default);
    ValueTask<StockAuthorityStatus> RefreshAsync(int page, CancellationToken ct = default);
}
