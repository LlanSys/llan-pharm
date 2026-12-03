using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
namespace LP.Application.Features.Operations.ProfessionalAccess;

internal static class ProfessionalAuthorityEvidence
{
    internal static async Task<(IReadOnlyList<ProfessionalIdentity> Identities, IReadOnlyList<ProfessionalCredential> Credentials)> LatestCredentials(IOperationsUnitOfWork unit, string actorId, DateTimeOffset now, CancellationToken ct)
    {
        var identities = await unit.ProfessionalIdentityRecords.ListAsync(q => q.Where(x => x.ActorId == actorId && x.RetiredAt == null).OrderBy(x => x.Id).Take(3), ct).ConfigureAwait(false);

        if (identities.Count > 2)
        {
            return ([], []);
        }

        var ids = identities.Select(x => x.Id).ToArray();
        // The unique actor/kind index bounds this to two latest records in one SQL query; revoked evidence is never filtered away before choosing the latest revision.
        var credentials = await unit.ProfessionalCredentialRecords.ListAsync(q => q.Where(x => ids.Contains(x.IdentityId) && x.ValidFrom <= now)
            .GroupBy(x => x.IdentityId).Select(g => g.OrderByDescending(x => x.Revision).First()), ct).ConfigureAwait(false);

        return (identities, credentials);
    }
    internal static async Task<BranchPracticePermit?> LatestPermit(IOperationsUnitOfWork unit, Guid branchId, DateTimeOffset now, CancellationToken ct)
    {
        var rows = await unit.BranchPracticePermitRecords.ListAsync(q => q.Where(x => x.BranchId == branchId && x.ValidFrom <= now).OrderByDescending(x => x.Revision).Take(1), ct).ConfigureAwait(false);
        return rows.FirstOrDefault();
    }
    internal static Task<BranchDutyAssignment?> Duty(IOperationsUnitOfWork unit, Guid branchId, string actorId, DateTimeOffset now, CancellationToken ct)
    {
        return unit.BranchDutyAssignmentRecords.FirstOrDefaultAsync(x => x.BranchId == branchId && x.ActorId == actorId && x.Duty == BranchDuty.Professional && x.RevokedAt == null && x.GrantedAt <= now && x.ValidUntil > now, ct);
    }
}
