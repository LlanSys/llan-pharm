using LP.SharedKernel.Dtos.Common;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;

internal interface IAccountingLedgerClient
{
    Task<AppResponse<T>> GetAsync<T>(string resource, CancellationToken ct = default);
    Task<AppResponse<Guid>> PostAsync(string resource, object? request, CancellationToken ct = default);
    Task<AppResponse<T>> PostForAsync<T>(string resource, object? request, CancellationToken ct = default);
    Task<AppResponse<Guid>> UploadAsync(string resource, MultipartFormDataContent form, CancellationToken ct = default);
    Task<AppResponse<Guid>> PutAsync(string resource, object request, CancellationToken ct = default);
}
