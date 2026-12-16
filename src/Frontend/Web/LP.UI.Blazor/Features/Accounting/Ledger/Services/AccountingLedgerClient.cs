using LP.SharedKernel.Dtos.Common;
using LP.UI.Blazor.Configuration;
using LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using Microsoft.Extensions.Options;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Services;

internal sealed class AccountingLedgerClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IAccountingLedgerClient
{
    private string Root => $"api/v{settings.Value.Version}/accounting/";

    public Task<AppResponse<T>> GetAsync<T>(string resource, CancellationToken ct = default)
    {
        return api.SendAsync<T>(HttpMethod.Get, Root + resource, cancellationToken: ct);
    }

    // Ledger writes are never retried by transport: a repeated post could take a second journal number.
    public Task<AppResponse<Guid>> PostAsync(string resource, object? request, CancellationToken ct = default)
    {
        return api.SendAsync<Guid>(HttpMethod.Post, Root + resource, request, cancellationToken: ct, allowTransportRetries: false);
    }

    public Task<AppResponse<T>> PostForAsync<T>(string resource, object? request, CancellationToken ct = default)
    {
        return api.SendAsync<T>(HttpMethod.Post, Root + resource, request, cancellationToken: ct, allowTransportRetries: false);
    }

    public Task<AppResponse<Guid>> UploadAsync(string resource, MultipartFormDataContent form, CancellationToken ct = default)
    {
        return api.SendMultipartAsync<Guid>(Root + resource, form, cancellationToken: ct);
    }

    public Task<AppResponse<Guid>> PutAsync(string resource, object request, CancellationToken ct = default)
    {
        return api.SendAsync<Guid>(HttpMethod.Put, Root + resource, request, cancellationToken: ct, allowTransportRetries: false);
    }
}
