using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.Enrollment;

public sealed record GetBranchesQuery() : IRequest<AppResponse<IReadOnlyList<BranchResponse>>>, ICachableRequest
{
    public string CacheGroup => "operations-enrollment";
    public string Discriminator => "GetBranchesQuery";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
