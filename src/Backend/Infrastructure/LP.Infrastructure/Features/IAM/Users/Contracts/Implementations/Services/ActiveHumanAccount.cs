using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Features.IAM.Users.Enums;
using LP.Domain.Shared.Contracts.Common;
namespace LP.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;

internal sealed class ActiveHumanAccount(IIamUnitOfWork unit, ICurrentTenantProvider tenant, TimeProvider clock) : IActiveHumanAccount
{
    public Task<bool> IsEligibleAsync(string actorId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        return unit.UserRepository.AnyAsync(x => x.Id == actorId && x.TenantId == tenant.TenantId && x.Kind == AccountKind.Human
            && !x.IsDeleted && x.IsActive && x.EmailConfirmed && x.TwoFactorEnabled
            && (x.AdministratorInvitationId == null || x.AdministratorSetupCompletedAt != null)
            && (x.LockoutEnd == null || x.LockoutEnd <= now), ct);
    }
}
