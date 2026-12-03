using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Configuration;
using LP.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LP.UI.Blazor.Features.Operations.StockFoundation.Contracts.Interfaces;
using Microsoft.Extensions.Options;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Services;

internal sealed class StockFoundationClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IStockFoundationClient
{
    private string Root => $"api/v{settings.Value.Version}/operations/stock/";

    public Task<AppResponse<T>> GetAsync<T>(string resource, CancellationToken ct = default)
    {
        return api.SendAsync<T>(HttpMethod.Get, Root + resource, cancellationToken: ct);
    }

    public Task<AppResponse<PageResponse<T>>> ListAsync<T>(string resource, string query = "", CancellationToken ct = default)
    {
        return api.SendAsync<PageResponse<T>>(HttpMethod.Get, Root + resource + query, cancellationToken: ct);
    }

    public Task<AppResponse<Guid>> WriteAsync<T>(string resource, T request, CancellationToken ct = default)
    {
        return api.SendAsync<Guid>(HttpMethod.Post, Root + resource, request, cancellationToken: ct, allowTransportRetries: false);
    }

    public Task<AppResponse<Guid>> IssueAsync(Guid transferId, CancellationToken ct = default)
    {
        return api.SendAsync<Guid>(HttpMethod.Post, Root + $"transfers/{transferId:D}/issue", cancellationToken: ct);
    }

    public Task<AppResponse<PackResponse>> ScanAsync(string barcode, CancellationToken ct = default)
    {
        return api.SendAsync<PackResponse>(HttpMethod.Get, Root + "barcode?code=" + Uri.EscapeDataString(barcode), cancellationToken: ct);
    }
}
