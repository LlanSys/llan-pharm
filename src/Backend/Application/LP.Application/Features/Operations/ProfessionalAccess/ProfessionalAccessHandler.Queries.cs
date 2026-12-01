using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
namespace LP.Application.Features.Operations.ProfessionalAccess;

internal sealed partial class ProfessionalAccessHandler
{
    private static AppResponse<PageResponse<T>> Page<T>(IReadOnlyList<T> rows)
    {
        return AppResponses.Success(new PageResponse<T>(rows.Take(50).ToArray(), rows.Count > 50));
    }

    public async Task<AppResponse<PageResponse<ProfessionalCredentialResponse>>> Handle(GetProfessionalCredentialsQuery query, CancellationToken ct)
    {
        var rows = await unit.ProfessionalCredentialRecords.ListAsync(q => q.Where(x => !query.OnlyMine || x.Identity.ActorId == actor.ActorId).OrderByDescending(x => x.VerifiedAt).ThenByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new ProfessionalCredentialResponse(x.Id, x.IdentityId, x.Identity.ActorId, x.Identity.Kind.ToString(), x.Identity.Registration, x.Revision, x.Licence, x.ValidFrom, x.ValidUntil, x.Evidence, x.VerifiedBy, x.VerifiedAt, x.RevokedAt, x.RevocationReason, x.Identity.RetiredAt, x.Identity.RetirementReason)), ct).ConfigureAwait(false);

        return Page(rows);
    }
    public async Task<AppResponse<PageResponse<BranchDutyResponse>>> Handle(GetBranchDutiesQuery query, CancellationToken ct)
    {
        var rows = await unit.BranchDutyAssignmentRecords.ListAsync(q => q.Where(x => (!query.OnlyMine || x.ActorId == actor.ActorId) && (!query.BranchId.HasValue || x.BranchId == query.BranchId.Value)).OrderByDescending(x => x.GrantedAt).ThenByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new BranchDutyResponse(x.Id, x.BranchId, x.ActorId, x.Duty.ToString(), x.GrantedAt, x.ValidUntil, x.Reason, x.RevokedAt, x.RevocationReason, x.Branch.Name)), ct).ConfigureAwait(false);

        return Page(rows);
    }
    public async Task<AppResponse<PageResponse<BranchPermitResponse>>> Handle(GetBranchPermitsQuery query, CancellationToken ct)
    {
        var rows = await unit.BranchPracticePermitRecords.ListAsync(q => q.Where(x => !query.BranchId.HasValue || x.BranchId == query.BranchId.Value).OrderByDescending(x => x.VerifiedAt).ThenByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new BranchPermitResponse(x.Id, x.BranchId, x.Revision, x.Premises, x.Licence, x.Category, x.ValidFrom, x.ValidUntil, x.Evidence, x.VerifiedBy, x.RevokedAt, x.RevocationReason)), ct).ConfigureAwait(false);

        return Page(rows);
    }
    public async Task<AppResponse<PageResponse<ProfessionalPolicyResponse>>> Handle(GetProfessionalPoliciesQuery query, CancellationToken ct)
    {
        var rows = await unit.ProfessionalPolicyRecords.ListAsync(q => q.Where(x => (!query.OnlyMine || x.ResponsibleActorId == actor.ActorId) && (!query.BranchId.HasValue || x.BranchId == query.BranchId.Value)).OrderByDescending(x => x.PreparedAt).ThenByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new ProfessionalPolicyResponse(x.Id, x.BranchId, x.Version, x.Jurisdiction, x.ResponsibleActorId, (int)x.PharmacistActions, (int)x.TechnologistActions, x.ValidFrom, x.ValidUntil, x.Rules, x.Source, x.PreparedBy, x.ApprovedAt, x.ApprovedBy, x.ReviewEvidence, x.RevokedAt, x.RevocationReason)), ct).ConfigureAwait(false);

        return Page(rows);
    }
    public async Task<AppResponse<PageResponse<ProfessionalAuditResponse>>> Handle(GetProfessionalAuditQuery query, CancellationToken ct)
    {
        var rows = await unit.ProfessionalAccessAuditRecords.ListAsync(q => q.Where(x => !query.BranchId.HasValue || x.BranchId == query.BranchId.Value).OrderByDescending(x => x.OccurredAt).ThenByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new ProfessionalAuditResponse(x.Id, x.EntityId, x.BranchId, x.Kind, x.ActorId, x.OccurredAt)), ct).ConfigureAwait(false);

        return Page(rows);
    }
}
