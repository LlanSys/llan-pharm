using System.Security.Claims;
using LP.Domain.Features.ControlPlane.Support.Entities;
namespace LP.Application.Features.ControlPlane.Support;
public interface ISupportSessionGuard
{
 Task<SupportGrant?> ValidateAsync(ClaimsPrincipal principal,CancellationToken ct);
}
