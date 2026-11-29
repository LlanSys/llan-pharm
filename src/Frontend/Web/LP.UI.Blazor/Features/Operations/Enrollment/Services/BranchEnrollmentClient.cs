using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.UI.Blazor.Configuration;
using LP.UI.Blazor.Features.Operations.Enrollment.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using Microsoft.Extensions.Options;
namespace LP.UI.Blazor.Features.Operations.Enrollment.Services;

internal sealed class BranchEnrollmentClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IBranchEnrollmentClient
{
    private string Root => $"api/v{settings.Value.Version}/operations";
    public Task<AppResponse<IReadOnlyList<BranchResponse>>> BranchesAsync()
    {
        return api.SendAsync<IReadOnlyList<BranchResponse>>(HttpMethod.Get, Root + "/branches");
    }
    public Task<AppResponse<BranchResponse>> CreateAsync(CreateBranchRequest request)
    {
        return api.SendAsync<BranchResponse>(HttpMethod.Post, Root + "/branches", request, allowTransportRetries: false);
    }
    public Task<AppResponse<bool>> DeactivateAsync(Guid branchId)
    {
        return api.SendAsync<bool>(HttpMethod.Post, Root + $"/branches/{branchId:D}/deactivate");
    }
    public Task<AppResponse<IReadOnlyList<TillResponse>>> TillsAsync(Guid branchId)
    {
        return api.SendAsync<IReadOnlyList<TillResponse>>(HttpMethod.Get, Root + $"/branches/{branchId:D}/tills");
    }
    public Task<AppResponse<EnrollmentInvitationResponse>> IssueAsync(IssueEnrollmentRequest request)
    {
        return api.SendAsync<EnrollmentInvitationResponse>(HttpMethod.Post, Root + "/enrollments", request, allowTransportRetries: false);
    }
    public Task<AppResponse<bool>> RevokeAsync(Guid id, RevokeTillRequest request)
    {
        return api.SendAsync<bool>(HttpMethod.Post, Root + $"/tills/{id:D}/revoke", request);
    }
    public Task<AppResponse<IReadOnlyList<EnrollmentAuditResponse>>> AuditAsync()
    {
        return api.SendAsync<IReadOnlyList<EnrollmentAuditResponse>>(HttpMethod.Get, Root + "/enrollment-audit");
    }
}
