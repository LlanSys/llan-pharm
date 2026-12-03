using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.Enrollment;

public sealed record GetTillsQuery(Guid BranchId) : IRequest<AppResponse<IReadOnlyList<TillResponse>>>, ICachableRequest
{
    public string CacheGroup => "operations-enrollment";
    public string Discriminator => $"tills:{BranchId:D}";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
