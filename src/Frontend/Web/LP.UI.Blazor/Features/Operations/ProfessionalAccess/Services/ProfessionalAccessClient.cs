using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.UI.Blazor.Configuration;
using LP.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LP.UI.Blazor.Features.Operations.ProfessionalAccess.Contracts.Interfaces;
using Microsoft.Extensions.Options;
namespace LP.UI.Blazor.Features.Operations.ProfessionalAccess.Services;

internal sealed class ProfessionalAccessClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IProfessionalAccessClient
{
    private string Root => $"api/v{settings.Value.Version}/operations/professional-access/";
    public Task<AppResponse<PageResponse<T>>> ListAsync<T>(string resource, int page, CancellationToken ct)
    {
        return api.SendAsync<PageResponse<T>>(HttpMethod.Get, Root + resource + "?page=" + page.ToString(CultureInfo.InvariantCulture), cancellationToken: ct);
    }

    public Task<AppResponse<Guid>> WriteAsync<T>(string resource, T request, CancellationToken ct)
    {
        return api.SendAsync<Guid>(HttpMethod.Post, Root + resource, request, cancellationToken: ct, allowTransportRetries: false);
    }

    public Task<AppResponse<ProfessionalAccessDecision>> AssessAsync(Guid branchId, string action, CancellationToken ct)
    {
        return api.SendAsync<ProfessionalAccessDecision>(HttpMethod.Post, Root + $"branches/{branchId:D}/assess-{action}", cancellationToken: ct, allowTransportRetries: false);
    }
}
