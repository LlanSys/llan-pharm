using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.Enrollment;

public sealed record GetEnrollmentAuditQuery() : IRequest<AppResponse<IReadOnlyList<EnrollmentAuditResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Branch, till enrollment and audit state gates device access and must show current state.";
}
