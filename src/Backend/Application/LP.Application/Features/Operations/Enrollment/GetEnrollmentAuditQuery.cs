using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.Enrollment;

public sealed record GetEnrollmentAuditQuery() : IRequest<AppResponse<IReadOnlyList<EnrollmentAuditResponse>>>, ICachableRequest
{
    public string CacheGroup => "operations-enrollment";
    public string Discriminator => "GetEnrollmentAuditQuery";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
