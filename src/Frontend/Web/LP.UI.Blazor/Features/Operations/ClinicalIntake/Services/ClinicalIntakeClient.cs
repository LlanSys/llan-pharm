using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.UI.Blazor.Configuration;
using LP.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using Microsoft.Extensions.Options;

namespace LP.UI.Blazor.Features.Operations.ClinicalIntake.Services;

internal sealed class ClinicalIntakeClient(IBackendApiClient api, IOptions<BackendApiSettings> settings)
{
    private string Root => $"api/v{settings.Value.Version}/operations/clinical-intake/";

    public Task<AppResponse<T>> PostAsync<T>(string resource, object request, CancellationToken ct)
    {
        return api.SendAsync<T>(HttpMethod.Post, Root + resource, request,
            cancellationToken: ct, allowTransportRetries: false);
    }

    public Task<AppResponse<T>> ReadAsync<T>(string resource, int page, CancellationToken ct)
    {
        return api.SendAsync<T>(HttpMethod.Get, Root + resource + "?page=" + page.ToString(CultureInfo.InvariantCulture),
            cancellationToken: ct);
    }
}
