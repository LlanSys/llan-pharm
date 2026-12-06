using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Support;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Support;
public sealed record GetSupportGrantsQuery(bool Platform = false) : IRequest<AppResponse<IReadOnlyList<SupportGrantResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Support grants and audit are security-sensitive and must show current grant, expiry and revocation state.";
}
