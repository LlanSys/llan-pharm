using LP.Domain.Features.Operations.Branches.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.Enrollment.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
using System.Security.Cryptography;
namespace LP.Application.Features.Operations.Enrollment;

internal sealed class EnrollmentHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant,
    ICurrentActorProvider actor, TimeProvider clock) :
    IRequestHandler<CreateBranchCommand, AppResponse<BranchResponse>>,
    IRequestHandler<IssueEnrollmentCommand, AppResponse<EnrollmentInvitationResponse>>,
    IRequestHandler<RedeemEnrollmentCommand, AppResponse<EnrollmentReceipt>>,
    IRequestHandler<RevokeTillCommand, AppResponse<bool>>,
    IRequestHandler<DeactivateBranchCommand, AppResponse<bool>>,
    IRequestHandler<GetBranchesQuery, AppResponse<IReadOnlyList<BranchResponse>>>,
    IRequestHandler<GetTillsQuery, AppResponse<IReadOnlyList<TillResponse>>>,
    IRequestHandler<GetEnrollmentAuditQuery, AppResponse<IReadOnlyList<EnrollmentAuditResponse>>>
{
    public Task<AppResponse<BranchResponse>> Handle(CreateBranchCommand command, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var code = command.Request.Code.Trim().ToUpperInvariant();

            if (await unit.Branches.AnyAsync(branch => branch.Code == code, ct).ConfigureAwait(false))
            {
                return AppResponses.Failure<BranchResponse>("That branch code is already in use.");
            }
            var branch = new PharmacyBranch { TenantId = tenant.TenantId, Code = code,
                Name = command.Request.Name.Trim(), CreatedBy = actor.ActorId };

            await unit.Branches.CreateAsync(branch, ct).ConfigureAwait(false);
            await RecordAsync(branch.Id, null, "branch_created", actor.ActorId, null, CaptureInstant(), ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(new BranchResponse(branch.Id, branch.Code, branch.Name, branch.IsActive));
        }, ct);
    }

    public Task<AppResponse<EnrollmentInvitationResponse>> Handle(IssueEnrollmentCommand command, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var branch = await unit.Branches.FirstOrDefaultAsync(item => item.Id == command.Request.BranchId && item.IsActive, ct).ConfigureAwait(false);

            if (branch is null)
            {
                return AppResponses.NotFound<EnrollmentInvitationResponse>("An active branch was not found.");
            }
            var now = CaptureInstant();
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var till = new TillRegistration { TenantId = tenant.TenantId, BranchId = branch.Id,
                Name = command.Request.Name.Trim(), TokenHash = EnrollmentProof.HashToken(token),
                ExpiresAt = now.AddMinutes(15), CreatedBy = actor.ActorId };

            await unit.Tills.CreateAsync(till, ct).ConfigureAwait(false);
            await RecordAsync(branch.Id, till.Id, "enrollment_issued", actor.ActorId, null, now, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(new EnrollmentInvitationResponse(tenant.TenantId, branch.Id, till.Id, token, till.ExpiresAt));
        }, ct);
    }

    public Task<AppResponse<EnrollmentReceipt>> Handle(RedeemEnrollmentCommand command, CancellationToken ct)
    {
        var request = command.Request;

        if (!EnrollmentProof.Verify(tenant.TenantId, request))
        {
            return Task.FromResult(InvalidEnrollment());
        }
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var hash = EnrollmentProof.HashToken(request.Token);
            var till = await unit.Tills.FirstOrDefaultAsync(item => item.Id == request.DeviceId && item.TokenHash == hash, ct).ConfigureAwait(false);
            var branch = till is null ? null : await unit.Branches.FirstOrDefaultAsync(item => item.Id == till.BranchId && item.IsActive, ct).ConfigureAwait(false);
            var now = CaptureInstant();
            var wasEnrolled = till?.InstallationId.HasValue == true;

            if (await unit.Tills.AnyAsync(item => item.InstallationId == request.InstallationId && item.Id != request.DeviceId, ct).ConfigureAwait(false))
            {
                return InvalidEnrollment();
            }

            if (till is null || branch is null || !till.TryEnroll(request.InstallationId, request.PublicKey, now))
            {
                return InvalidEnrollment();
            }

            if (!wasEnrolled)
            {
                await unit.Tills.UpdateAsync(till, ct).ConfigureAwait(false);
                await RecordAsync(branch.Id, till.Id, "enrollment_completed", $"device:{till.Id:D}", null, now, ct).ConfigureAwait(false);
                await unit.CompleteAsync(ct).ConfigureAwait(false);
            }
            return AppResponses.Success(new EnrollmentReceipt(tenant.TenantId, branch.Id, till.Id,
                request.InstallationId, branch.Name, till.Name, till.EnrolledAt!.Value));
        }, ct);
    }

    public Task<AppResponse<bool>> Handle(RevokeTillCommand command, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var till = await unit.Tills.FirstOrDefaultAsync(item => item.Id == command.DeviceId, ct).ConfigureAwait(false);

            if (till is null)
            {
                return AppResponses.NotFound<bool>("The till was not found.");
            }
            var now = CaptureInstant();

            if (till.Revoke(actor.ActorId, command.Request.Reason.Trim(), now))
            {
                await unit.Tills.UpdateAsync(till, ct).ConfigureAwait(false);
                await RecordAsync(till.BranchId, till.Id, "till_revoked", actor.ActorId, command.Request.Reason.Trim(), now, ct).ConfigureAwait(false);
                await unit.CompleteAsync(ct).ConfigureAwait(false);
            }
            return AppResponses.Success(true);
        }, ct);
    }

    public Task<AppResponse<bool>> Handle(DeactivateBranchCommand command, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var branch = await unit.Branches.FirstOrDefaultAsync(item => item.Id == command.BranchId, ct).ConfigureAwait(false);

            if (branch is null)
            {
                return AppResponses.NotFound<bool>("The branch was not found.");
            }

            if (branch.IsActive)
            {
                var now = CaptureInstant();
                branch.Deactivate(actor.ActorId, now);
                await unit.Branches.UpdateAsync(branch, ct).ConfigureAwait(false);
                await RecordAsync(branch.Id, null, "branch_deactivated", actor.ActorId, null, now, ct).ConfigureAwait(false);
                await unit.CompleteAsync(ct).ConfigureAwait(false);
            }
            return AppResponses.Success(true);
        }, ct);
    }

    public async Task<AppResponse<IReadOnlyList<BranchResponse>>> Handle(GetBranchesQuery command, CancellationToken ct)
    {
        var rows = await unit.Branches.ListAsync(query => query.OrderBy(branch => branch.Code)
            .Select(branch => new BranchResponse(branch.Id, branch.Code, branch.Name, branch.IsActive)).Take(100), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<BranchResponse>>(rows);
    }

    public async Task<AppResponse<IReadOnlyList<TillResponse>>> Handle(GetTillsQuery command, CancellationToken ct)
    {
        var now = CaptureInstant();
        var rows = await unit.Tills.ListAsync(query => query.Where(till => till.BranchId == command.BranchId)
            .OrderByDescending(till => till.CreatedAt).ThenByDescending(till => till.Id)
            .Select(till => new TillResponse(till.Id, till.BranchId, till.Name,
                till.RevokedAt.HasValue ? "Revoked" : till.EnrolledAt.HasValue ? "Registered" : till.ExpiresAt <= now ? "Expired" : "Awaiting pairing",
                till.ExpiresAt, till.EnrolledAt, till.RevokedAt)).Take(100), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<TillResponse>>(rows);
    }

    public async Task<AppResponse<IReadOnlyList<EnrollmentAuditResponse>>> Handle(GetEnrollmentAuditQuery command, CancellationToken ct)
    {
        var rows = await unit.Audit.ListAsync(query => query.OrderByDescending(item => item.OccurredAt).ThenByDescending(item => item.Id)
            .Select(item => new EnrollmentAuditResponse(item.Id, item.BranchId, item.DeviceId, item.Action,
                item.ActorId, item.OccurredAt, item.Reason)).Take(100), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<EnrollmentAuditResponse>>(rows);
    }

    private Task RecordAsync(Guid branchId, Guid? deviceId, string action, string actorId, string? reason,
        DateTimeOffset now, CancellationToken ct)
    {
        return unit.Audit.CreateAsync(new EnrollmentAudit { TenantId = tenant.TenantId, BranchId = branchId,
            DeviceId = deviceId, Action = action, ActorId = actorId, Reason = reason, OccurredAt = now,
            CreatedBy = actorId }, ct);
    }

    private DateTimeOffset CaptureInstant()
    {
        var instant = clock.GetUtcNow();
        // PostgreSQL persists microseconds. The first response must equal a retry read from storage.
        return instant.AddTicks(-(instant.Ticks % 10));
    }

    private static AppResponse<EnrollmentReceipt> InvalidEnrollment()
    {
        return AppResponses.Failure<EnrollmentReceipt>("The pairing code or device proof is invalid, expired or closed.");
    }
}
