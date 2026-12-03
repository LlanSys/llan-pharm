using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
namespace LP.UI.Blazor.Features.Operations.Enrollment.Contracts.Interfaces;

internal interface IBranchEnrollmentClient
{
    Task<AppResponse<IReadOnlyList<BranchResponse>>> BranchesAsync();
    Task<AppResponse<BranchResponse>> CreateAsync(CreateBranchRequest request);
    Task<AppResponse<bool>> DeactivateAsync(Guid branchId);
    Task<AppResponse<IReadOnlyList<TillResponse>>> TillsAsync(Guid branchId);
    Task<AppResponse<EnrollmentInvitationResponse>> IssueAsync(IssueEnrollmentRequest request);
    Task<AppResponse<bool>> RevokeAsync(Guid id, RevokeTillRequest request);
    Task<AppResponse<IReadOnlyList<EnrollmentAuditResponse>>> AuditAsync();
}
