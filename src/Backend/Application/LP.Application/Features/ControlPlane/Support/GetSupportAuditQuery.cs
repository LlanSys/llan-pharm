using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Support;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Support;
public sealed record GetSupportAuditQuery(Guid GrantId, bool Platform = false) : IRequest<AppResponse<IReadOnlyList<SupportAuditResponse>>>, ICachableRequest
{
 public string CacheGroup => "support";
 public string Discriminator => "GetSupportAuditQuery";
 public string? CacheUserId => null;
 public bool IsVersioned => false;
 public bool BypassCache => true;
}
