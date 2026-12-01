using LP.Application.Features.Operations.ProfessionalAccess;
using LP.Domain.Features.Operations.Contracts;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal static class ClinicalIntakeScope
{
    internal static async Task<bool> CanUseBranchAsync(IOperationsUnitOfWork unit, Guid branchId, string actorId,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        return await unit.Branches.AnyAsync(x => x.Id == branchId && x.IsActive && x.LegalOwnerId != null,
                cancellationToken).ConfigureAwait(false)
            && await ProfessionalAuthorityEvidence.Duty(unit, branchId, actorId, now, cancellationToken)
                .ConfigureAwait(false) is not null;
    }
}
