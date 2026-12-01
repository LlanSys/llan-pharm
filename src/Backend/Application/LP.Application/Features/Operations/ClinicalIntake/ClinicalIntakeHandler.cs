using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Application.Features.Operations.ProfessionalAccess;
using LP.Domain.Features.Operations.ClinicalIntake.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

internal sealed class ClinicalIntakeHandler(
    IOperationsUnitOfWork unit,
    ICurrentTenantProvider tenant,
    ICurrentActorProvider actor,
    IActiveHumanAccount accounts,
    TimeProvider clock) :
    IRequestHandler<RegisterPatientCommand, AppResponse<Guid>>,
    IRequestHandler<MergePatientsCommand, AppResponse<Guid>>,
    IRequestHandler<RecordPrescriptionIntakeCommand, AppResponse<Guid>>,
    IRequestHandler<SearchPatientsQuery, AppResponse<PageResponse<PatientRecordResponse>>>,
    IRequestHandler<GetPrescriptionIntakesQuery, AppResponse<PageResponse<PrescriptionIntakeResponse>>>,
    IRequestHandler<GetIntakeBranchesQuery, AppResponse<PageResponse<ClinicalIntakeBranchResponse>>>
{
    private const int PageSize = 25;
    private const string HumanRequired = "Sign in with a current named account and MFA.";
    private const string BranchUnavailable = "Prescription intake is unavailable for this branch.";
    private const string ReplayConflict = "This operation already has different details.";

    public Task<AppResponse<Guid>> Handle(RegisterPatientCommand command, CancellationToken ct)
    {
        var request = command.Request;
        return InTenantTransaction(async now =>
        {
            var previous = await unit.PatientRecords.FirstOrDefaultAsync(
                x => x.OperationId == request.OperationId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.Matches(request.Name, request.DateOfBirth, actor.ActorId)
                    ? AppResponses.Success(previous.Id)
                    : AppResponses.Failure<Guid>(ReplayConflict);
            }

            if (request.DateOfBirth > KenyaDate(now))
            {
                return AppResponses.Failure<Guid>("Date of birth cannot be in the future.");
            }

            var record = new PatientRecord(request.OperationId, request.Name, request.DateOfBirth, actor.ActorId, now)
            {
                TenantId = tenant.TenantId
            };

            await unit.PatientRecords.CreateAsync(record, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(record.Id);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(MergePatientsCommand command, CancellationToken ct)
    {
        var request = command.Request;
        return InTenantTransaction(async now =>
        {
            var previous = await unit.PatientMerges.FirstOrDefaultAsync(
                x => x.OperationId == request.OperationId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.Matches(request.SourceId, request.TargetId, request.Reason, actor.ActorId)
                    ? AppResponses.Success(previous.TargetId)
                    : AppResponses.Failure<Guid>(ReplayConflict);
            }

            var records = await unit.PatientRecords.ListAsync(q => q
                .Where(x => (x.Id == request.SourceId || x.Id == request.TargetId) && x.Merge == null)
                .Select(x => x.Id), ct).ConfigureAwait(false);

            if (records.Count != 2)
            {
                return AppResponses.Failure<Guid>("Select two different current patient records.");
            }

            // Keep a single-hop alias and preserve the target of every previous merge.
            if (await unit.PatientMerges.AnyAsync(x => x.TargetId == request.SourceId, ct).ConfigureAwait(false))
            {
                return AppResponses.Failure<Guid>(
                    "This record already has merged aliases. Keep it as the surviving record.");
            }

            var merge = new PatientMerge(request.OperationId, request.SourceId, request.TargetId,
                request.Reason, actor.ActorId, now)
            {
                TenantId = tenant.TenantId
            };

            await unit.PatientMerges.CreateAsync(merge, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(request.TargetId);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(RecordPrescriptionIntakeCommand command, CancellationToken ct)
    {
        var request = command.Request;
        return InTenantTransaction(async now =>
        {
            if (!await CanUseBranch(command.BranchId, now, ct).ConfigureAwait(false))
            {
                return AppResponses.Failure<Guid>(BranchUnavailable);
            }

            var previous = await unit.PrescriptionIntakes.FirstOrDefaultAsync(
                x => x.OperationId == request.OperationId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.BranchId == command.BranchId && previous.Matches(request.PatientId,
                    request.Source, request.Prescriber, request.PrescriberReference, request.IssuedOn,
                    request.ValidThrough, actor.ActorId)
                    ? AppResponses.Success(previous.Id)
                    : AppResponses.Failure<Guid>(ReplayConflict);
            }

            if (request.IssuedOn > KenyaDate(now))
            {
                return AppResponses.Failure<Guid>("Prescription issue date cannot be in the future.");
            }

            if (!await unit.PatientRecords.AnyAsync(x => x.Id == request.PatientId && x.Merge == null, ct)
                .ConfigureAwait(false))
            {
                return AppResponses.Failure<Guid>("Select a current patient record.");
            }

            var draft = new PrescriptionIntake(request.OperationId, command.BranchId, request.PatientId,
                request.Source, request.Prescriber, request.PrescriberReference, request.IssuedOn,
                request.ValidThrough, actor.ActorId, now)
            {
                TenantId = tenant.TenantId
            };

            await unit.PrescriptionIntakes.CreateAsync(draft, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(draft.Id);
        }, ct);
    }

    public async Task<AppResponse<PageResponse<PatientRecordResponse>>> Handle(SearchPatientsQuery query,
        CancellationToken ct)
    {
        if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<PageResponse<PatientRecordResponse>>(HumanRequired);
        }

        var term = query.Request.Query.Trim().ToUpperInvariant();
        var isId = Guid.TryParse(term, out var id);
        var rows = await unit.PatientRecords.ListAsync(q => q
            .Where(x => isId ? x.Id == id : x.SearchName.StartsWith(term))
            .OrderBy(x => x.SearchName).ThenBy(x => x.Id).Take(PageSize + 1)
            .Select(x => new PatientRecordResponse(x.Id, x.Name, x.DateOfBirth,
                x.Merge == null ? null : x.Merge.TargetId)), ct).ConfigureAwait(false);

        return Page(rows);
    }

    public Task<AppResponse<PageResponse<PrescriptionIntakeResponse>>> Handle(GetPrescriptionIntakesQuery query,
        CancellationToken ct)
    {
        return InTenantTransaction(async now =>
        {
            if (!await CanUseBranch(query.BranchId, now, ct).ConfigureAwait(false))
            {
                return AppResponses.Failure<PageResponse<PrescriptionIntakeResponse>>(BranchUnavailable);
            }

            var target = await unit.PatientMerges.FirstOrDefaultAsync(x => x.SourceId == query.PatientId, ct)
                .ConfigureAwait(false);

            var id = target?.TargetId ?? query.PatientId;
            var rows = await unit.PrescriptionIntakes.ListAsync(q => q
                .Where(x => x.BranchId == query.BranchId &&
                    (x.PatientId == id || (x.Patient.Merge != null && x.Patient.Merge.TargetId == id)))
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                .Skip(query.Page * PageSize).Take(PageSize + 1)
                .Select(x => new PrescriptionIntakeResponse(x.Id, x.PatientId, x.Source, x.Prescriber,
                    x.PrescriberReference, x.IssuedOn, x.ValidThrough, x.CreatedAt)), ct).ConfigureAwait(false);

            return Page(rows);
        }, ct);
    }

    public async Task<AppResponse<PageResponse<ClinicalIntakeBranchResponse>>> Handle(GetIntakeBranchesQuery query,
        CancellationToken ct)
    {
        if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<PageResponse<ClinicalIntakeBranchResponse>>(HumanRequired);
        }

        var now = clock.GetUtcNow();
        var rows = await unit.BranchDutyAssignmentRecords.ListAsync(q => q.Where(x =>
                x.ActorId == actor.ActorId && x.Duty == BranchDuty.Professional && x.RevokedAt == null
                && x.GrantedAt <= now && x.ValidUntil > now && x.Branch.IsActive && x.Branch.LegalOwnerId != null)
            .OrderBy(x => x.Branch.Name).ThenBy(x => x.BranchId).Skip(query.Page * PageSize).Take(PageSize + 1)
            .Select(x => new ClinicalIntakeBranchResponse(x.BranchId, x.Branch.Name)), ct).ConfigureAwait(false);

        return Page(rows);
    }

    private Task<AppResponse<T>> InTenantTransaction<T>(Func<DateTimeOffset, Task<AppResponse<T>>> operation,
        CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);

            if (!await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false))
            {
                return AppResponses.Failure<T>(HumanRequired);
            }

            return await operation(clock.GetUtcNow()).ConfigureAwait(false);
        }, ct);
    }

    private async Task<bool> CanUseBranch(Guid branchId, DateTimeOffset now, CancellationToken ct)
    {
        return await unit.Branches.AnyAsync(x => x.Id == branchId && x.IsActive && x.LegalOwnerId != null, ct)
                .ConfigureAwait(false)
            && await ProfessionalAuthorityEvidence.Duty(unit, branchId, actor.ActorId, now, ct)
                .ConfigureAwait(false) is not null;
    }

    private static DateOnly KenyaDate(DateTimeOffset now)
    {
        return DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(3)).DateTime);
    }

    private static AppResponse<PageResponse<T>> Page<T>(IReadOnlyList<T> rows)
    {
        return AppResponses.Success(new PageResponse<T>(rows.Take(PageSize).ToArray(), rows.Count > PageSize));
    }
}
