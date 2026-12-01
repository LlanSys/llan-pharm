using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.UI.Blazor.Features.Operations.ProfessionalAccess.Contracts.Interfaces;

internal interface IProfessionalAccessClient
{
    Task<AppResponse<PageResponse<T>>> ListAsync<T>(string resource, int page, CancellationToken ct);
    Task<AppResponse<Guid>> WriteAsync<T>(string resource, T request, CancellationToken ct);
    Task<AppResponse<ProfessionalAccessDecision>> AssessAsync(Guid branchId, string action, CancellationToken ct);
}
