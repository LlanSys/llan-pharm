using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.Application.Features.Operations.ProfessionalAccess;

internal sealed partial class ProfessionalAccessHandler
{
    public async Task<AppResponse<Guid>> Handle(ApproveProfessionalPolicyCommand command, CancellationToken ct)
    {
        var r = command.Request;
        var scope = await unit.ProfessionalPolicyRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

        if (scope is null)
        {
            return Fail("The policy record is unavailable.");
        }

        return await Write(r.OperationId, "policy.approve", new
        {
            command.Id,
            Request = r
        }, scope.BranchId, async now =>
        {
            var policy = await unit.ProfessionalPolicyRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (policy is null || policy.ResponsibleActorId != actor.ActorId || policy.PreparedBy == actor.ActorId || policy.ApprovedAt.HasValue || policy.RevokedAt.HasValue || policy.ValidUntil <= now
                || !await Branch(policy.BranchId, ct).ConfigureAwait(false))
            {
                return Fail("An independent current responsible professional must review this draft policy.");
            }

            if (await unit.ProfessionalPolicyRecords.AnyAsync(x => x.BranchId == policy.BranchId && x.ApprovedAt != null && x.Version >= policy.Version, ct).ConfigureAwait(false))
            {
                return Fail("A newer or equal policy approval is already retained. Prepare a new version.");
            }

            var reviewed = await ProfessionalAuthorityEvidence.LatestCredentials(unit, actor.ActorId, now, ct).ConfigureAwait(false);
            var credential = reviewed.Credentials.FirstOrDefault(x => x.Id == r.CredentialId);
            var duty = await ProfessionalAuthorityEvidence.Duty(unit, policy.BranchId, actor.ActorId, now, ct).ConfigureAwait(false);
            var permit = await ProfessionalAuthorityEvidence.LatestPermit(unit, policy.BranchId, now, ct).ConfigureAwait(false);

            if (credential is null || !credential.IsCurrentAt(now) || duty is null || permit is null || !permit.IsCurrentAt(now)
                || credential.ValidUntil < policy.ValidUntil || duty.ValidUntil < policy.ValidUntil || permit.ValidUntil < policy.ValidUntil)
            {
                return Fail("Current personal licence, professional branch duty and premises evidence must cover the full policy validity.");
            }

            policy.Approve(actor.ActorId, credential.Id, duty.Id, permit.Id, r.Evidence, now);
            await unit.ProfessionalPolicyRecords.UpdateAsync(policy, ct).ConfigureAwait(false);
            return AppResponses.Success(policy.Id);
        }, ct).ConfigureAwait(false);
    }
    public async Task<AppResponse<Guid>> Handle(RevokeProfessionalCredentialCommand command, CancellationToken ct)
    {
        var scope = await unit.ProfessionalCredentialRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

        if (scope is null)
        {
            return Fail("The credential record is unavailable.");
        }

        var r = command.Request;
        return await Write(r.OperationId, "professionalcredential.revoke", new
        {
            command.Id,
            Request = r
        }, null, async now =>
        {
            var row = await unit.ProfessionalCredentialRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The credential record is unavailable.");
            }

            if (row.RevokedAt.HasValue)
            {
                return row.RevocationReason == r.Reason.Trim() ? AppResponses.Success(row.Id) : Fail("Revocation evidence cannot be replaced.");
            }

            row.Revoke(actor.ActorId, r.Reason, now);
            await unit.ProfessionalCredentialRecords.UpdateAsync(row, ct).ConfigureAwait(false);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }
    public async Task<AppResponse<Guid>> Handle(RevokeBranchDutyCommand command, CancellationToken ct)
    {
        var scope = await unit.BranchDutyAssignmentRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

        if (scope is null)
        {
            return Fail("The branch duty record is unavailable.");
        }

        var r = command.Request;
        return await Write(r.OperationId, "branchduty.revoke", new
        {
            command.Id,
            Request = r
        }, scope.BranchId, async now =>
        {
            var row = await unit.BranchDutyAssignmentRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The branch duty record is unavailable.");
            }

            if (row.RevokedAt.HasValue)
            {
                return row.RevocationReason == r.Reason.Trim() ? AppResponses.Success(row.Id) : Fail("Revocation evidence cannot be replaced.");
            }

            row.Revoke(actor.ActorId, r.Reason, now);
            await unit.BranchDutyAssignmentRecords.UpdateAsync(row, ct).ConfigureAwait(false);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }
    public async Task<AppResponse<Guid>> Handle(RevokeBranchPermitCommand command, CancellationToken ct)
    {
        var scope = await unit.BranchPracticePermitRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

        if (scope is null)
        {
            return Fail("The premises record is unavailable.");
        }

        var r = command.Request;
        return await Write(r.OperationId, "branchpermit.revoke", new
        {
            command.Id,
            Request = r
        }, scope.BranchId, async now =>
        {
            var row = await unit.BranchPracticePermitRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The premises record is unavailable.");
            }

            if (row.RevokedAt.HasValue)
            {
                return row.RevocationReason == r.Reason.Trim() ? AppResponses.Success(row.Id) : Fail("Revocation evidence cannot be replaced.");
            }

            row.Revoke(actor.ActorId, r.Reason, now);
            await unit.BranchPracticePermitRecords.UpdateAsync(row, ct).ConfigureAwait(false);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }
    public async Task<AppResponse<Guid>> Handle(RevokeProfessionalPolicyCommand command, CancellationToken ct)
    {
        var scope = await unit.ProfessionalPolicyRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

        if (scope is null)
        {
            return Fail("The policy record is unavailable.");
        }

        var r = command.Request;
        return await Write(r.OperationId, "professionalpolicy.revoke", new
        {
            command.Id,
            Request = r
        }, scope.BranchId, async now =>
        {
            var row = await unit.ProfessionalPolicyRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The policy record is unavailable.");
            }

            if (row.RevokedAt.HasValue)
            {
                return row.RevocationReason == r.Reason.Trim() ? AppResponses.Success(row.Id) : Fail("Revocation evidence cannot be replaced.");
            }

            row.Revoke(actor.ActorId, r.Reason, now);
            await unit.ProfessionalPolicyRecords.UpdateAsync(row, ct).ConfigureAwait(false);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }
    public async Task<AppResponse<ProfessionalAccessDecision>> Handle(AssessProfessionalAccessQuery query, CancellationToken ct)
    {
        return AppResponses.Success(await eligibility.EvaluateAsync(query.BranchId, query.Action, query.Offline, ct).ConfigureAwait(false));
    }
    public Task<AppResponse<Guid>> Handle(RetireProfessionalIdentityCommand command, CancellationToken ct)
    {
        var r = command.Request;
        return Write(r.OperationId, "identity.retire", new
        {
            command.Id,
            Request = r
        }, null, async now =>
        {
            var identity = await unit.ProfessionalIdentityRecords.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (identity is null || identity.ActorId == actor.ActorId)
            {
                return Fail("A different authorized reviewer must retire this registration identity.");
            }

            if (identity.RetiredAt.HasValue)
            {
                return identity.RetirementReason == r.Reason.Trim() ? AppResponses.Success(identity.Id) : Fail("Original retirement evidence cannot be replaced.");
            }

            identity.Retire(actor.ActorId, r.Reason, now);
            await unit.ProfessionalIdentityRecords.UpdateAsync(identity, ct).ConfigureAwait(false);
            return AppResponses.Success(identity.Id);
        }, ct);
    }

}
