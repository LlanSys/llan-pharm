using System.Security.Cryptography;
using System.Text.Json;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Application.Features.Operations.ProfessionalAccess;
using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.ClinicalIntake.Enums;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed class PrescriptionReleaseHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant,
    ICurrentActorProvider actor, IActiveHumanAccount accounts, ProfessionalAccessEvaluator authority,
    IPrescriptionRegimenProtection regimens, IPrescriptionSafetyProtection safety,
    IPrescriptionEvidenceProtector evidenceProtection, IPrescriptionReleaseProtection protection, TimeProvider clock) :
    IRequestHandler<RecordPrescriptionSupplyRuleCommand, AppResponse<PrescriptionSupplyRuleResponse>>,
    IRequestHandler<RecordPrescriptionReleaseDecisionCommand, AppResponse<PrescriptionReleaseDecisionResponse>>,
    IRequestHandler<GetPrescriptionReleaseQuery, AppResponse<PrescriptionReleaseState>>
{
    private const int PageSize = 20;
    private const string Unavailable = "The prescription or reviewed regimen is unavailable for this branch.";
    private const string Changed = "This prescription line has changed. Refresh its release state.";
    private const string ReplayConflict = "This operation already has different details.";

    public Task<AppResponse<PrescriptionSupplyRuleResponse>> Handle(RecordPrescriptionSupplyRuleCommand command, CancellationToken ct)
    {
        return InScope(command.BranchId, command.IntakeId, command.RegimenRevisionId, async (scope, now) =>
        {
            var access = await Evaluate(command.BranchId, now, ct).ConfigureAwait(false);

            if (access.PolicyId != command.Request.PolicyId
                || !await IsResponsible(access, ct).ConfigureAwait(false))
            {
                return Fail<PrescriptionSupplyRuleResponse>("Only the responsible professional for the current branch policy can review this product rule.");
            }

            if (!await IsLatest(scope.Revision, ct).ConfigureAwait(false)
                || !await ProductIsCurrent(scope.Document.Product, ct).ConfigureAwait(false))
            {
                return Fail<PrescriptionSupplyRuleResponse>(Changed);
            }

            var request = command.Request;
            var product = scope.Document.Product;
            var prior = await unit.PrescriptionSupplyRules.FirstOrDefaultAsync(x => x.OperationId == request.OperationId, ct)
                .ConfigureAwait(false);

            if (prior is not null)
            {
                var previousId = prior.Revision == 1 ? null : await unit.PrescriptionSupplyRules.FirstOrDefaultAsync(q => q
                    .Where(x => x.PolicyId == prior.PolicyId && x.ProductId == prior.ProductId && x.Revision == prior.Revision - 1)
                    .Select(x => (Guid?)x.Id), ct).ConfigureAwait(false);

                return previousId == request.ExpectedRuleId && prior.PolicyId == request.PolicyId && prior.ProductId == product.ProductId
                    && prior.FormulationId == product.FormulationId && prior.SourceVersion == product.SourceVersion && prior.CatalogVersion == product.CatalogVersion
                    && prior.CreatedBy == actor.ActorId && prior.Classification == request.Classification
                    && prior.AllowPartial == request.AllowPartial && prior.EvidenceReference == request.EvidenceReference.Trim()
                    ? AppResponses.Success(ToResponse(prior))
                    : Fail<PrescriptionSupplyRuleResponse>(ReplayConflict);
            }

            var latest = await LatestRule(request.PolicyId, product.ProductId, ct).ConfigureAwait(false);

            if (latest?.Id != request.ExpectedRuleId || latest?.Revision == int.MaxValue)
            {
                return Fail<PrescriptionSupplyRuleResponse>("The supply rule changed. Refresh before saving a new rule.");
            }

            var rule = new PrescriptionSupplyRule(request.OperationId, command.BranchId, request.PolicyId,
                product.ProductId, product.FormulationId, product.SourceVersion, product.CatalogVersion, (latest?.Revision ?? 0) + 1,
                request.Classification, request.AllowPartial, request.EvidenceReference, actor.ActorId, now)
                { TenantId = tenant.TenantId };

            await unit.PrescriptionSupplyRules.CreateAsync(rule, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(ToResponse(rule));
        }, ct);
    }

    public Task<AppResponse<PrescriptionReleaseDecisionResponse>> Handle(RecordPrescriptionReleaseDecisionCommand command, CancellationToken ct)
    {
        return InScope(command.BranchId, command.IntakeId, command.RegimenRevisionId, async (scope, now) =>
        {
            var request = command.Request;
            var access = await Evaluate(command.BranchId, now, ct).ConfigureAwait(false);

            if (!access.Allowed || access.PolicyId is not { } policyId || access.PolicyVersion is not { } policyVersion
                || access.CredentialId is not { } credential || access.DutyId is not { } duty || access.PermitId is not { } permit)
            {
                return Fail<PrescriptionReleaseDecisionResponse>(access.Reason);
            }

            var prior = await unit.PrescriptionReleaseDecisions.FirstOrDefaultAsync(x => x.OperationId == request.OperationId, ct)
                .ConfigureAwait(false);

            if (prior is not null)
            {
                var saved = ReadDecision(prior);
                return prior.RegimenRevisionId == command.RegimenRevisionId && prior.IntakeId == command.IntakeId
                    && prior.CreatedBy == actor.ActorId && saved is not null && saved.Details == request
                    ? AppResponses.Success(saved)
                    : Fail<PrescriptionReleaseDecisionResponse>(ReplayConflict);
            }

            var balance = await Balance(scope.Revision, ct).ConfigureAwait(false);

            if (balance.Sequence != request.ExpectedSequence || !await IsLatest(scope.Revision, ct).ConfigureAwait(false))
            {
                return Fail<PrescriptionReleaseDecisionResponse>(Changed);
            }

            if (request.Outcome == "Authorize")
            {
                var error = await AuthorizationError(scope, request, balance, policyId, now, ct).ConfigureAwait(false);

                if (error is not null)
                {
                    return Fail<PrescriptionReleaseDecisionResponse>(error);
                }
            }

            var id = Guid.CreateVersion7();
            var response = new PrescriptionReleaseDecisionResponse(id, scope.Revision.Id, balance.Sequence + 1,
                request, scope.Document.Product.BaseUnit, actor.ActorId, now, policyId, policyVersion, credential, duty, permit);

            var row = new PrescriptionReleaseDecision(id, request.OperationId, command.IntakeId, scope.Revision.LineId,
                scope.Revision.Id, response.Sequence, request.Quantity,
                protection.Protect(tenant.TenantId, id, JsonSerializer.Serialize(response)), actor.ActorId, now)
                { TenantId = tenant.TenantId };

            await unit.PrescriptionReleaseDecisions.CreateAsync(row, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(response);
        }, ct);
    }

    public Task<AppResponse<PrescriptionReleaseState>> Handle(GetPrescriptionReleaseQuery query, CancellationToken ct)
    {
        return InScope(query.BranchId, query.IntakeId, query.RegimenRevisionId, async (scope, now) =>
        {
            var product = scope.Document.Product;
            var access = await Evaluate(query.BranchId, now, ct).ConfigureAwait(false);
            var rule = access.PolicyId is { } policyId ? await LatestRule(policyId, product.ProductId, ct).ConfigureAwait(false) : null;
            var balance = await Balance(scope.Revision, ct).ConfigureAwait(false);
            var latestSafety = await LatestSafety(query.IntakeId, ct).ConfigureAwait(false);
            var evidence = await unit.PrescriptionEvidenceRecords.ListAsync(q => q
                .Where(x => x.IntakeId == query.IntakeId && x.Status == PrescriptionEvidenceStatus.Clean)
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Take(20)
                .Select(x => new { x.Id, x.ContentType, x.CreatedAt }), ct).ConfigureAwait(false);

            var history = await unit.PrescriptionReleaseDecisions.ListAsync(q => q
                .Where(x => x.IntakeId == query.IntakeId && x.LineId == scope.Revision.LineId)
                .OrderByDescending(x => x.Sequence).Skip(query.Page * PageSize).Take(PageSize + 1), ct)
                .ConfigureAwait(false);

            var decisions = new List<PrescriptionReleaseDecisionResponse>(PageSize);

            foreach (var entry in history.Take(PageSize))
            {
                if (ReadDecision(entry) is not { } decision)
                {
                    return Fail<PrescriptionReleaseState>("The release history cannot be read. Check workspace protection keys.");
                }

                decisions.Add(decision);
            }

            var isLatest = await IsLatest(scope.Revision, ct).ConfigureAwait(false);
            var canSetRule = await IsResponsible(access, ct).ConfigureAwait(false);
            var total = scope.Review?.ConfirmedQuantity;
            var remaining = balance.OtherRevision ? 0 : Math.Max(0, (total ?? 0) - balance.Quantity);
            var sources = evidence.Select(x => new PrescriptionReleaseEvidence(x.Id, x.ContentType, x.CreatedAt)).ToArray();

            return AppResponses.Success(new PrescriptionReleaseState(scope.Revision.Id, product.Name, product.BaseUnit,
                isLatest, total, balance.Quantity, remaining, balance.Sequence, balance.OtherRevision, access.PolicyId, canSetRule,
                rule is null ? null : ToResponse(rule), ReadSafety(latestSafety, now), sources, decisions, history.Count > PageSize));
        }, ct);
    }

    private async Task<string?> AuthorizationError(Scope scope, RecordPrescriptionReleaseDecisionRequest request,
        ReleaseBalance balance, Guid policyId, DateTimeOffset now, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(3)).DateTime);
        var intake = scope.Intake;

        if (intake.IssuedOn > day || intake.ValidThrough is not { } end || end < day)
        {
            return "Authorization requires a current prescription with a recorded validity end.";
        }

        if (scope.Review is not { } review || review.PolicyId != policyId || !scope.Document.Quantity.CanReview)
        {
            return "Confirm a current quantity and label under this branch policy before authorizing release.";
        }

        var product = scope.Document.Product;
        var rule = await LatestRule(policyId, product.ProductId, ct).ConfigureAwait(false);

        if (rule is null || rule.Id != request.RuleId || rule.Classification != "Routine"
            || rule.FormulationId != product.FormulationId || rule.SourceVersion != product.SourceVersion || rule.CatalogVersion != product.CatalogVersion
            || !await ProductIsCurrent(product, ct).ConfigureAwait(false))
        {
            return "Authorization requires a current routine rule for this exact approved medicine and branch policy.";
        }

        if (balance.OtherRevision)
        {
            return "An earlier revision already has authorized quantity. Reconcile that authorization before authorizing this correction.";
        }

        var available = review.ConfirmedQuantity - balance.Quantity;

        if (request.Quantity > available || (!rule.AllowPartial && request.Quantity != available))
        {
            return "The quantity exceeds the remaining authorization balance or the product rule requires the full balance.";
        }

        var currentSafety = await LatestSafety(intake.Id, ct).ConfigureAwait(false);

        if (currentSafety?.Id != request.SafetyRevisionId || ReadSafety(currentSafety, now) is not { CanUseForRelease: true })
        {
            return "Use the latest safety record with recorded allergy history and current interaction source evidence.";
        }

        var attachment = await unit.PrescriptionEvidenceRecords.FirstOrDefaultAsync(x => x.Id == request.EvidenceId
            && x.IntakeId == intake.Id && x.Status == PrescriptionEvidenceStatus.Clean && x.CheckedAt != null, ct)
            .ConfigureAwait(false);

        if (attachment is null || PrescriptionEvidenceHandler.OpenVerified(attachment, tenant.TenantId, evidenceProtection) is not { } content)
        {
            return "Select a clean prescription attachment that passes stored file integrity verification.";
        }

        CryptographicOperations.ZeroMemory(content);

        return null;
    }

    private Task<AppResponse<T>> InScope<T>(Guid branchId, Guid intakeId, Guid revisionId,
        Func<Scope, DateTimeOffset, Task<AppResponse<T>>> operation, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var now = StoragePrecision(clock.GetUtcNow());

            if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false)
                || !await ClinicalIntakeScope.CanUseBranchAsync(unit, branchId, actor.ActorId, now, ct).ConfigureAwait(false))
            {
                return Fail<T>(Unavailable);
            }

            var intake = await unit.PrescriptionIntakes.FirstOrDefaultAsync(x => x.Id == intakeId && x.BranchId == branchId, ct)
                .ConfigureAwait(false);

            if (intake is null)
            {
                return Fail<T>(Unavailable);
            }

            var revision = await unit.PrescriptionRegimenRevisions.FirstOrDefaultAsync(x => x.Id == revisionId
                && x.IntakeId == intakeId, ct).ConfigureAwait(false);

            if (revision is null || Decode<PrescriptionRegimenDocument>(regimens.TryUnprotect(
                tenant.TenantId, revision.Id, revision.ProtectedDocument)) is not { } document)
            {
                return Fail<T>(Unavailable);
            }

            var reviewed = revision.ProtectedReview is { } encrypted
                ? Decode<PrescriptionRegimenReviewResponse>(regimens.TryUnprotect(tenant.TenantId, revision.Id, encrypted, review: true))
                : null;

            return await operation(new Scope(intake, revision, document, reviewed), now).ConfigureAwait(false);
        }, ct);
    }

    private Task<ProfessionalAccessDecision> Evaluate(Guid branchId, DateTimeOffset now, CancellationToken ct)
    {
        return authority.EvaluateUnderLockAsync(branchId, ProfessionalAction.ReleaseSupply, false, now, ct);
    }

    private Task<bool> IsResponsible(ProfessionalAccessDecision access, CancellationToken ct)
    {
        return access.Allowed && access.PolicyId is { } policyId
            ? unit.ProfessionalPolicyRecords.AnyAsync(x => x.Id == policyId && x.ResponsibleActorId == actor.ActorId, ct)
            : Task.FromResult(false);
    }

    private Task<PrescriptionSupplyRule?> LatestRule(Guid policyId, Guid productId, CancellationToken ct)
    {
        return unit.PrescriptionSupplyRules.FirstOrDefaultAsync(q => q.Where(x => x.PolicyId == policyId && x.ProductId == productId)
            .OrderByDescending(x => x.Revision).Select(x => x), ct);
    }

    private Task<PrescriptionSafetyRevision?> LatestSafety(Guid intakeId, CancellationToken ct)
    {
        return unit.PrescriptionSafetyRevisions.FirstOrDefaultAsync(q => q.Where(x => x.IntakeId == intakeId)
            .OrderByDescending(x => x.Revision).Select(x => x), ct);
    }

    private async Task<ReleaseBalance> Balance(PrescriptionRegimenRevision revision, CancellationToken ct)
    {
        var balance = await unit.PrescriptionReleaseDecisions.FirstOrDefaultAsync(q => q
            .Where(x => x.IntakeId == revision.IntakeId && x.LineId == revision.LineId)
            .GroupBy(x => x.LineId).Select(x => new ReleaseBalance(x.Max(y => y.Sequence), x.Sum(y => (long)y.Quantity),
                x.Any(y => y.Quantity > 0 && y.RegimenRevisionId != revision.Id))), ct).ConfigureAwait(false);

        return balance ?? new ReleaseBalance(0, 0, false);
    }

    private async Task<bool> IsLatest(PrescriptionRegimenRevision revision, CancellationToken ct)
    {
        return !await unit.PrescriptionRegimenRevisions.AnyAsync(x => x.IntakeId == revision.IntakeId
            && x.LineId == revision.LineId && x.Revision > revision.Revision, ct).ConfigureAwait(false);
    }

    private async Task<bool> ProductIsCurrent(PrescriptionRegimenProduct snapshot, CancellationToken ct)
    {
        var product = await unit.CatalogProducts.FirstOrDefaultAsync(q => q.Where(x => x.Id == snapshot.ProductId
            && x.Category == "Medicine" && x.ApprovedAt != null && x.RetiredAt == null && !x.IsDeleted && !x.WholeContainerOnly && x.SupplyPackUnits == null
            && x.FormulationId == snapshot.FormulationId)
            .Select(x => new { x.Name, x.BaseUnit, x.SourceVersion, x.Version }), ct).ConfigureAwait(false);

        if (product is null)
        {
            return false;
        }

        var formulation = await unit.CatalogFormulations.FirstOrDefaultAsync(q => q.Where(x => x.Id == snapshot.FormulationId
            && x.VerifiedAt != null && !x.IsDeleted).Select(x => new { x.Route, x.SourceVersion }), ct).ConfigureAwait(false);

        return formulation is not null && snapshot == new PrescriptionRegimenProduct(snapshot.ProductId, snapshot.FormulationId,
            product.Name, product.BaseUnit, formulation.Route, $"{product.SourceVersion} / {formulation.SourceVersion}", product.Version);
    }

    private PrescriptionReleaseSafety? ReadSafety(PrescriptionSafetyRevision? revision, DateTimeOffset now)
    {
        if (revision is null || Decode<PrescriptionSafetyDocument>(safety.TryUnprotect(tenant.TenantId,
            revision.Id, revision.ProtectedPayload)) is not { } document)
        {
            return null;
        }

        var request = document.Request;
        var current = request.AllergyStatus is "NoKnownAllergies" or "Reported"
            && request.Interaction is { SourceValidUntil: { } until } interaction
            && interaction.CheckedAt <= now && now < until;

        return new PrescriptionReleaseSafety(revision.Id, request.AllergyStatus, request.Allergies,
            request.AllergySource, request.Interaction, request.PatientConcern, current);
    }

    private PrescriptionReleaseDecisionResponse? ReadDecision(PrescriptionReleaseDecision row)
    {
        return Decode<PrescriptionReleaseDecisionResponse>(protection.TryUnprotect(tenant.TenantId, row.Id, row.ProtectedDecision));
    }

    private static T? Decode<T>(string? json) where T : class
    {
        if (json is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static PrescriptionSupplyRuleResponse ToResponse(PrescriptionSupplyRule rule)
    {
        return new PrescriptionSupplyRuleResponse(rule.Id, rule.PolicyId, rule.Revision, rule.Classification,
            rule.AllowPartial, rule.EvidenceReference, rule.CreatedBy, StoragePrecision(rule.CreatedAt));
    }

    private static DateTimeOffset StoragePrecision(DateTimeOffset instant)
    {
        // PostgreSQL timestamps retain microseconds. Match both new and replayed responses.
        return new DateTimeOffset(instant.UtcTicks - instant.UtcTicks % 10, TimeSpan.Zero);
    }

    private static AppResponse<T> Fail<T>(string message)
    {
        return AppResponses.Failure<T>(message);
    }

    private sealed record Scope(PrescriptionIntake Intake, PrescriptionRegimenRevision Revision,
        PrescriptionRegimenDocument Document, PrescriptionRegimenReviewResponse? Review);

    private sealed record ReleaseBalance(int Sequence, long Quantity, bool OtherRevision);
}
