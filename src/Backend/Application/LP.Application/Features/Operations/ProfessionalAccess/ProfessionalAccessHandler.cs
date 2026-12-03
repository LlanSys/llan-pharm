using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.ProfessionalAccess.Entities;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using MediatR;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
namespace LP.Application.Features.Operations.ProfessionalAccess;

internal sealed partial class ProfessionalAccessHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant, ICurrentActorProvider actor, TimeProvider clock, IActiveHumanAccount accounts, IProfessionalAccessEvaluator eligibility) :
    IRequestHandler<RetireProfessionalIdentityCommand, AppResponse<Guid>>,
    IRequestHandler<RecordProfessionalCredentialCommand, AppResponse<Guid>>,
    IRequestHandler<AssignBranchDutyCommand, AppResponse<Guid>>,
    IRequestHandler<RecordBranchPermitCommand, AppResponse<Guid>>,
    IRequestHandler<DraftProfessionalPolicyCommand, AppResponse<Guid>>,
    IRequestHandler<ApproveProfessionalPolicyCommand, AppResponse<Guid>>,
    IRequestHandler<RevokeProfessionalCredentialCommand, AppResponse<Guid>>,
    IRequestHandler<RevokeBranchDutyCommand, AppResponse<Guid>>,
    IRequestHandler<RevokeBranchPermitCommand, AppResponse<Guid>>,
    IRequestHandler<RevokeProfessionalPolicyCommand, AppResponse<Guid>>,
    IRequestHandler<GetProfessionalCredentialsQuery, AppResponse<PageResponse<ProfessionalCredentialResponse>>>,
    IRequestHandler<GetBranchDutiesQuery, AppResponse<PageResponse<BranchDutyResponse>>>,
    IRequestHandler<GetBranchPermitsQuery, AppResponse<PageResponse<BranchPermitResponse>>>,
    IRequestHandler<GetProfessionalPoliciesQuery, AppResponse<PageResponse<ProfessionalPolicyResponse>>>,
    IRequestHandler<GetProfessionalAuditQuery, AppResponse<PageResponse<ProfessionalAuditResponse>>>,
    IRequestHandler<AssessProfessionalAccessQuery, AppResponse<ProfessionalAccessDecision>>
{
    private static AppResponse<Guid> Fail(string message)
    {
        return AppResponses.Failure<Guid>(message);
    }

    private DateTimeOffset Now()
    {
        var now = clock.GetUtcNow();
        return new DateTimeOffset(now.Ticks - now.Ticks % 10, TimeSpan.Zero);
    }
    private Task<bool> Branch(Guid id, CancellationToken ct)
    {
        return unit.Branches.AnyAsync(x => x.Id == id && x.IsActive && x.LegalOwnerId != null, ct);
    }

    private Task<AppResponse<Guid>> Write(Guid operationId, string kind, object request, Guid? branchId, Func<DateTimeOffset, Task<AppResponse<Guid>>> action, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);

            if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false))
            {
                return Fail("A current named human account with MFA is required.");
            }

            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
            {
                ActorId = actor.ActorId,
                Kind = kind,
                Request = request
            }))));

            var prior = await unit.ProfessionalAccessAuditRecords.FirstOrDefaultAsync(x => x.Id == operationId, ct).ConfigureAwait(false);

            if (prior is not null)
            {
                return prior.RequestHash == hash ? AppResponses.Success(prior.EntityId) : Fail("This operation identity already has different evidence.");
            }
            // Claim operation IDs across this feature before any tracked mutation. The immutable audit is the replay owner.
            if (await unit.ProfessionalIdentityRecords.AnyAsync(x => x.Id == operationId, ct).ConfigureAwait(false)
                || await unit.ProfessionalCredentialRecords.AnyAsync(x => x.Id == operationId, ct).ConfigureAwait(false)
                || await unit.BranchDutyAssignmentRecords.AnyAsync(x => x.Id == operationId, ct).ConfigureAwait(false)
                || await unit.BranchPracticePermitRecords.AnyAsync(x => x.Id == operationId, ct).ConfigureAwait(false)
                || await unit.ProfessionalPolicyRecords.AnyAsync(x => x.Id == operationId, ct).ConfigureAwait(false))
            {
                return Fail("This operation identity is already in use.");
            }

            var now = Now();
            var result = await action(now).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return result;
            }

            await unit.ProfessionalAccessAuditRecords.CreateAsync(new ProfessionalAccessAudit(operationId, result.Data, branchId, kind, hash, actor.ActorId, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return result;
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(RecordProfessionalCredentialCommand command, CancellationToken ct)
    {
        var r = command.Request;
        return Write(r.OperationId, "credential.record", r, null, async now =>
        {
            if (r.ActorId == actor.ActorId || r.ValidUntil <= now || !await accounts.IsEligibleAsync(r.ActorId, ct).ConfigureAwait(false))
            {
                return Fail("An independent review and current human subject are required.");
            }

            var kind = Enum.Parse<ProfessionalKind>(r.Kind);
            var registration = r.Registration.Trim().ToUpperInvariant();
            var identity = await unit.ProfessionalIdentityRecords.FirstOrDefaultAsync(x => x.Kind == kind && x.Registration == registration && x.RetiredAt == null, ct).ConfigureAwait(false);

            if ((identity is not null && identity.ActorId != r.ActorId)
                || await unit.ProfessionalIdentityRecords.AnyAsync(x => x.ActorId == r.ActorId && x.Kind == kind && x.Registration != registration && x.RetiredAt == null, ct).ConfigureAwait(false))
            {
                return Fail("Registration ownership cannot be reassigned or silently replaced.");
            }

            var revision = 1;

            if (identity is not null)
            {
                var latest = await unit.ProfessionalCredentialRecords.ListAsync(q => q.Where(x => x.IdentityId == identity.Id).OrderByDescending(x => x.Revision).Take(1), ct).ConfigureAwait(false);
                revision = (latest.FirstOrDefault()?.Revision ?? 0) + 1;

                if (await unit.ProfessionalCredentialRecords.AnyAsync(x => x.IdentityId == identity.Id && x.Licence == r.Licence.Trim() && x.ValidFrom == r.ValidFrom && x.ValidUntil == r.ValidUntil, ct).ConfigureAwait(false))
                {
                    return Fail("This licence evidence is already recorded. Read its retained record.");
                }
            }
            // All business checks precede tracked additions because the shared transaction saves even a business rejection.
            if (identity is null)
            {
                identity = new ProfessionalIdentity(Guid.CreateVersion7(), r.ActorId, kind, registration, actor.ActorId) { TenantId = tenant.TenantId };
                await unit.ProfessionalIdentityRecords.CreateAsync(identity, ct).ConfigureAwait(false);
            }
            await unit.ProfessionalCredentialRecords.CreateAsync(new ProfessionalCredential(r.OperationId, identity.Id, revision, r.Licence, r.ValidFrom, r.ValidUntil, r.Evidence, actor.ActorId, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            return AppResponses.Success(r.OperationId);
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(AssignBranchDutyCommand command, CancellationToken ct)
    {
        var r = command.Request;
        return Write(r.OperationId, "duty.assign", r, r.BranchId, async now =>
        {
            if (!await Branch(r.BranchId, ct).ConfigureAwait(false) || r.ValidUntil <= now || !await accounts.IsEligibleAsync(r.ActorId, ct).ConfigureAwait(false))
            {
                return Fail("An active owned branch, current human and future expiry are required.");
            }

            var duty = Enum.Parse<BranchDuty>(r.Duty);

            if (await unit.BranchDutyAssignmentRecords.AnyAsync(x => x.BranchId == r.BranchId && x.ActorId == r.ActorId && x.Duty == duty && x.RevokedAt == null, ct).ConfigureAwait(false))
            {
                return Fail("Revoke the retained prior duty before assigning it again.");
            }

            if (duty == BranchDuty.Professional)
            {
                var reviewed = await ProfessionalAuthorityEvidence.LatestCredentials(unit, r.ActorId, now, ct).ConfigureAwait(false);

                if (!reviewed.Credentials.Any(x => x.IsCurrentAt(now)))
                {
                    return Fail("Reviewed current professional evidence is required for this duty.");
                }
            }
            await unit.BranchDutyAssignmentRecords.CreateAsync(new BranchDutyAssignment(r.OperationId, r.BranchId, r.ActorId, duty, r.ValidUntil, r.Reason, actor.ActorId, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            return AppResponses.Success(r.OperationId);
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(RecordBranchPermitCommand command, CancellationToken ct)
    {
        var r = command.Request;
        return Write(r.OperationId, "premises.record", r, r.BranchId, async now =>
        {
            if (!await Branch(r.BranchId, ct).ConfigureAwait(false) || r.ValidUntil <= now)
            {
                return Fail("An active owned branch and future premises expiry are required.");
            }

            var premises = r.Premises.Trim().ToUpperInvariant();

            if (await unit.BranchPracticePermitRecords.AnyAsync(x => x.Premises == premises && x.BranchId != r.BranchId, ct).ConfigureAwait(false))
            {
                return Fail("These premises are retained against another branch.");
            }

            if (await unit.BranchPracticePermitRecords.AnyAsync(x => x.BranchId == r.BranchId && x.Licence == r.Licence.Trim() && x.ValidFrom == r.ValidFrom && x.ValidUntil == r.ValidUntil, ct).ConfigureAwait(false))
            {
                return Fail("This premises licence is already recorded.");
            }

            var prior = await unit.BranchPracticePermitRecords.ListAsync(q => q.Where(x => x.BranchId == r.BranchId).OrderByDescending(x => x.Revision).Take(1), ct).ConfigureAwait(false);
            var revision = (prior.FirstOrDefault()?.Revision ?? 0) + 1;
            await unit.BranchPracticePermitRecords.CreateAsync(new BranchPracticePermit(r.OperationId, r.BranchId, revision, premises, r.Licence, r.Category, r.ValidFrom, r.ValidUntil, r.Evidence, actor.ActorId, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            return AppResponses.Success(r.OperationId);
        }, ct);
    }
    public Task<AppResponse<Guid>> Handle(DraftProfessionalPolicyCommand command, CancellationToken ct)
    {
        var r = command.Request;
        return Write(r.OperationId, "policy.draft", r, r.BranchId, async now =>
        {
            if (!await Branch(r.BranchId, ct).ConfigureAwait(false) || r.ValidUntil <= now || !await accounts.IsEligibleAsync(r.ResponsibleActorId, ct).ConfigureAwait(false))
            {
                return Fail("An active owned branch, named human reviewer and future policy expiry are required.");
            }

            if (await unit.ProfessionalPolicyRecords.AnyAsync(x => x.BranchId == r.BranchId && x.Version == r.Version, ct).ConfigureAwait(false))
            {
                return Fail("This policy version is already retained. Create a new version.");
            }

            await unit.ProfessionalPolicyRecords.CreateAsync(new ProfessionalPolicy(r.OperationId, r.BranchId, r.Version, r.ResponsibleActorId, (ProfessionalAction)r.PharmacistActions, (ProfessionalAction)r.TechnologistActions, r.ValidFrom, r.ValidUntil, r.Rules, r.Source, actor.ActorId, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            return AppResponses.Success(r.OperationId);
        }, ct);
    }
}
