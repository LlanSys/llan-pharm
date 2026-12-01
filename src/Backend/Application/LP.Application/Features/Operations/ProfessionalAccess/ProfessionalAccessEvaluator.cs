using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.Application.Features.Operations.ProfessionalAccess;

internal sealed class ProfessionalAccessEvaluator(IOperationsUnitOfWork unit, ICurrentActorProvider actor, TimeProvider clock, IActiveHumanAccount accounts) : IProfessionalAccessEvaluator
{
    public Task<ProfessionalAccessDecision> EvaluateAsync(Guid branchId, ProfessionalAction action, bool offline, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var rawNow = clock.GetUtcNow();
            var now = new DateTimeOffset(rawNow.Ticks - rawNow.Ticks % 10, TimeSpan.Zero);
            return await EvaluateUnderLockAsync(branchId, action, offline, now, ct).ConfigureAwait(false);
        }, ct);
    }

    // The caller must own the Operations transaction and tenant lock throughout evaluation and mutation.
    internal async Task<ProfessionalAccessDecision> EvaluateUnderLockAsync(Guid branchId, ProfessionalAction action,
        bool offline, DateTimeOffset now, CancellationToken ct)
    {
        ProfessionalAccessDecision Denied(string reason) => new(actor.ActorId, branchId, action.ToString(), false, reason, now, null, null, null, null, null, null);

        if (action is not (ProfessionalAction.ReviewPrescription or ProfessionalAction.AuthorizeSubstitution or ProfessionalAction.ReleaseSupply or ProfessionalAction.RestrictedSupply))
        {
            return Denied("The requested professional action is unavailable.");
        }

        if (offline)
        {
            return Denied("Offline professional workflows are not enabled. Completed inventory evidence remains retained.");
        }

        if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false))
        {
            return Denied("Your current human account and MFA eligibility could not be established.");
        }

        if (!await unit.Branches.AnyAsync(x => x.Id == branchId && x.IsActive && x.LegalOwnerId != null, ct).ConfigureAwait(false))
        {
            return Denied("Branch authority is unavailable.");
        }

        var duty = await ProfessionalAuthorityEvidence.Duty(unit, branchId, actor.ActorId, now, ct).ConfigureAwait(false);

        if (duty is null)
        {
            return Denied("You have no current professional duty for this branch.");
        }
        // Pick the newest effective approval before testing expiry/revocation. Never revive a stale older approval.
        var policies = await unit.ProfessionalPolicyRecords.ListAsync(q => q.Where(x => x.BranchId == branchId && x.ApprovedAt != null && x.ValidFrom <= now).OrderByDescending(x => x.Version).Take(1), ct).ConfigureAwait(false);
        var policy = policies.FirstOrDefault();

        if (policy is null || !policy.IsCurrentAt(now))
        {
            return Denied("This branch has no current approved professional policy.");
        }

        var permit = await ProfessionalAuthorityEvidence.LatestPermit(unit, branchId, now, ct).ConfigureAwait(false);

        if (permit is null || !permit.IsCurrentAt(now) || permit.Id != policy.ApprovalPermitId)
        {
            return Denied("Current premises evidence requires professional policy review.");
        }

        if (!await accounts.IsEligibleAsync(policy.ResponsibleActorId, ct).ConfigureAwait(false))
        {
            return Denied("The responsible professional's account is unavailable.");
        }

        var reviewerDuty = await ProfessionalAuthorityEvidence.Duty(unit, branchId, policy.ResponsibleActorId, now, ct).ConfigureAwait(false);

        if (reviewerDuty is null || reviewerDuty.Id != policy.ApprovalDutyId)
        {
            return Denied("The responsible professional's branch duty requires review.");
        }

        var reviewer = await ProfessionalAuthorityEvidence.LatestCredentials(unit, policy.ResponsibleActorId, now, ct).ConfigureAwait(false);
        var reviewerCredential = reviewer.Credentials.FirstOrDefault(x => x.Id == policy.ApprovalCredentialId);

        if (reviewerCredential is null || !reviewerCredential.IsCurrentAt(now))
        {
            return Denied("The responsible professional's licence requires review.");
        }

        var subject = actor.ActorId == policy.ResponsibleActorId ? reviewer : await ProfessionalAuthorityEvidence.LatestCredentials(unit, actor.ActorId, now, ct).ConfigureAwait(false);
        var kinds = subject.Identities.ToDictionary(x => x.Id, x => x.Kind);
        var credential = subject.Credentials.Where(x => x.IsCurrentAt(now) && kinds.TryGetValue(x.IdentityId, out var kind) && policy.Allows(kind, action)).OrderByDescending(x => x.ValidUntil).FirstOrDefault();

        if (credential is null)
        {
            return Denied("Your current reviewed qualification and this policy do not permit the requested action.");
        }

        var until = new[] { now.AddMinutes(5), duty.ValidUntil, policy.ValidUntil, permit.ValidUntil, reviewerDuty.ValidUntil, reviewerCredential.ValidUntil, credential.ValidUntil }.Min();
        return new ProfessionalAccessDecision(actor.ActorId, branchId, action.ToString(), true, "Current eligibility checked. A prescription workflow must recheck authority before committing its own decision.", now, until, policy.Id, policy.Version, credential.Id, duty.Id, permit.Id);
    }
}
