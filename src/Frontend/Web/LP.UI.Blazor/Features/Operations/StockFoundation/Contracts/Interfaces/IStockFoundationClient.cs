using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Contracts.Interfaces;

internal interface IStockFoundationClient
{
    Task<AppResponse<T>> GetAsync<T>(string resource, CancellationToken ct = default);
    Task<AppResponse<PageResponse<T>>> ListAsync<T>(string resource, string query = "", CancellationToken ct = default);
    Task<AppResponse<Guid>> WriteAsync<T>(string resource, T request, CancellationToken ct = default);
    Task<AppResponse<Guid>> IssueAsync(Guid transferId, CancellationToken ct = default);
    Task<AppResponse<PackResponse>> ScanAsync(string barcode, CancellationToken ct = default);
}
