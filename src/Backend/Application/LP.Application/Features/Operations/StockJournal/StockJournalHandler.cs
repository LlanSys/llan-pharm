using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Application.Features.Operations.StockAuthority;
using LP.Application.Features.Operations.StockAuthority.Contracts;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
using System.Text.Json;
namespace LP.Application.Features.Operations.StockJournal;

internal sealed partial class StockJournalHandler(IOperationsUnitOfWork unit, ICurrentTenantProvider tenant,
    ICurrentActorProvider actor, TimeProvider clock, IStockAuthorityCryptography crypto, IActiveHumanAccount accounts) :
    IRequestHandler<AssignOfflineStaffCommand, AppResponse<Guid>>,
    IRequestHandler<RevokeOfflineStaffCommand, AppResponse<Guid>>,
    IRequestHandler<AuthorizeOfflineStaffCommand, AppResponse<Guid>>,
    IRequestHandler<GetOwnOfflineAuthorityQuery, AppResponse<StockSignedEnvelope>>,
    IRequestHandler<GetOfflineStaffAssignmentsQuery, AppResponse<PageResponse<OfflineStaffAssignmentResponse>>>,
    IRequestHandler<GetJournalWindowsQuery, AppResponse<PageResponse<JournalWindowResponse>>>,
    IRequestHandler<InspectInventoryJournalCommand, AppResponse<JournalSignedResponse>>,
    IRequestHandler<UploadInventoryJournalCommand, AppResponse<JournalSignedResponse>>,
    IRequestHandler<SettleInventoryWindowCommand, AppResponse<JournalSignedResponse>>
{
    private DateTimeOffset Now()
    {
        var now = clock.GetUtcNow();
        return new DateTimeOffset(now.Ticks - now.Ticks % 10, TimeSpan.Zero);
    }
    private static AppResponse<T> Fail<T>(string message)
    {
        return AppResponses.Failure<T>(message);
    }

    private Task<AppResponse<T>> Write<T>(Func<Task<AppResponse<T>>> action, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () => { await unit.LockTenantAsync(ct).ConfigureAwait(false); return await action().ConfigureAwait(false); }, ct);
    }

    private async Task<bool> TakenAny(Guid[] ids, CancellationToken ct)
    {
        return await unit.OfflineStaffAssignments.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.OfflineStaffAuthorities.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.StockConsumptionEntries.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.StockWindowSettlements.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.AuthorityWindows.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.StockAllocations.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.StockBudgetReturns.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.StockDocuments.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.StockTransfers.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false)
            || await unit.InventoryEvents.AnyAsync(x => ids.Contains(x.Id), ct).ConfigureAwait(false);
    }
    public Task<AppResponse<Guid>> Handle(AssignOfflineStaffCommand command, CancellationToken ct)
    {
        return Write(async () =>
    {
        var r = command.Request;
        var previous = await unit.OfflineStaffAssignments.FirstOrDefaultAsync(x => x.Id == r.OperationId, ct).ConfigureAwait(false);

        if (previous is not null)
        {
            return previous.BranchId == r.BranchId && previous.ActorId == r.ActorId && previous.Reason == r.Reason.Trim()
                    ? AppResponses.Success(previous.Id) : Fail<Guid>("This assignment identity has different content.");
        }

        if (await TakenAny([r.OperationId], ct).ConfigureAwait(false)
            || !await accounts.IsEligibleAsync(r.ActorId, ct).ConfigureAwait(false)
            || !await unit.Branches.AnyAsync(x => x.Id == r.BranchId && x.IsActive && x.LegalOwnerId != null, ct).ConfigureAwait(false))
        {
            return Fail<Guid>("An active human account and owned branch are required.");
        }

        if (await unit.OfflineStaffAssignments.AnyAsync(x => x.BranchId == r.BranchId && x.ActorId == r.ActorId && x.RevokedAt == null, ct).ConfigureAwait(false))
        {
            return Fail<Guid>("This account already has an active branch assignment.");
        }

        await unit.OfflineStaffAssignments.CreateAsync(new OfflineStaffAssignment(r.OperationId, r.BranchId, r.ActorId, actor.ActorId, r.Reason, Now()) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return AppResponses.Success(r.OperationId);
    }, ct);
    }

    public Task<AppResponse<Guid>> Handle(RevokeOfflineStaffCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var row = await unit.OfflineStaffAssignments.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail<Guid>("The staff assignment is unavailable.");
            }

            if (row.RevokedAt.HasValue)
            {
                return row.RevocationReason == command.Request.Reason.Trim() ? AppResponses.Success(row.Id) : Fail<Guid>("Revocation evidence cannot be replaced.");
            }

            row.Revoke(actor.ActorId, command.Request.Reason, Now());
            await unit.OfflineStaffAssignments.UpdateAsync(row, ct).ConfigureAwait(false);
            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(row.Id);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(AuthorizeOfflineStaffCommand command, CancellationToken ct)
    {
        return Write(async () =>
        {
            var r = command.Request;
            var canonical = JsonSerializer.Serialize(new
            {
                r.WindowId,
                r.DeviceId,
                r.InstallationId,
                r.PublicKey,
                ActorId = actor.ActorId
            });

            var previous = await unit.OfflineStaffAuthorities.FirstOrDefaultAsync(x => x.Id == r.OperationId, ct).ConfigureAwait(false);

            if (previous is not null)
            {
                return previous.Canonical == canonical ? AppResponses.Success(previous.Id) : Fail<Guid>("This staff authority identity has different content.");
            }

            var now = Now();
            var proof = new JournalDeviceProof(r.WindowId, r.DeviceId, r.InstallationId, r.Challenge, r.Signature);
            var window = await DeviceWindow(proof, "staff", "", now, ct, InventoryJournalProtocol.StaffFrame(tenant.TenantId, r)).ConfigureAwait(false);

            if (window is null || !window.IsOpenAt(now) || !InventoryJournalProtocol.ValidKey(r.PublicKey)
                || !await accounts.IsEligibleAsync(actor.ActorId, ct).ConfigureAwait(false)
                || await TakenAny([r.OperationId], ct).ConfigureAwait(false))
            {
                return Fail<Guid>("Current human, device and window authority is required.");
            }

            var assignment = await unit.OfflineStaffAssignments.FirstOrDefaultAsync(x => x.BranchId == window.BranchId && x.ActorId == actor.ActorId && x.RevokedAt == null, ct).ConfigureAwait(false);

            if (assignment is null)
            {
                return Fail<Guid>("Your account has no current assignment to this branch.");
            }

            if ((await unit.OfflineStaffAuthorities.ListAsync(q => q.Where(x => x.WindowId == window.Id).OrderBy(x => x.Id).Skip(49).Take(1), ct).ConfigureAwait(false)).Any())
            {
                return Fail<Guid>("This window reached its staff authority capacity.");
            }

            var issuedAt = new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
            var maximumExpiry = issuedAt.AddHours(12);
            var expiresAt = window.ExpiresAt < maximumExpiry ? window.ExpiresAt : maximumExpiry;
            var payload = new OfflineStaffAuthorityPayload(1, "offline-inventory-staff", r.OperationId, assignment.Id, tenant.TenantId,
                            window.BranchId, window.DeviceId, window.InstallationId, window.Id, actor.ActorId, r.PublicKey, issuedAt, expiresAt, "inventory-12h-v1");

            var signed = crypto.Sign(payload);
            await unit.OfflineStaffAuthorities.CreateAsync(new OfflineStaffAuthority(r.OperationId, assignment.Id, window.Id, actor.ActorId,
                r.PublicKey, canonical, issuedAt, expiresAt, signed.KeyId, signed.Payload, signed.Signature)
            {
                TenantId = tenant.TenantId
            }, ct).ConfigureAwait(false);

            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(r.OperationId);
        }, ct);
    }

    public async Task<AppResponse<StockSignedEnvelope>> Handle(GetOwnOfflineAuthorityQuery query, CancellationToken ct)
    {
        var row = await unit.OfflineStaffAuthorities.FirstOrDefaultAsync(x => x.Id == query.Id && x.ActorId == actor.ActorId, ct).ConfigureAwait(false);
        return row is null ? Fail<StockSignedEnvelope>("Your staff authority is unavailable.") : AppResponses.Success(new StockSignedEnvelope(row.KeyId, row.Payload, row.Signature));
    }
    public async Task<AppResponse<PageResponse<OfflineStaffAssignmentResponse>>> Handle(GetOfflineStaffAssignmentsQuery query, CancellationToken ct)
    {
        var rows = await unit.OfflineStaffAssignments.ListAsync(q => q.OrderByDescending(x => x.GrantedAt).ThenByDescending(x => x.Id)
            .Skip(query.Page * 50).Take(51).Select(x => new OfflineStaffAssignmentResponse(x.Id, x.BranchId, x.ActorId, x.RevokedAt, x.Reason)), ct).ConfigureAwait(false);

        return AppResponses.Success(new PageResponse<OfflineStaffAssignmentResponse>(rows.Take(50).ToArray(), rows.Count > 50));
    }
    public async Task<AppResponse<PageResponse<JournalWindowResponse>>> Handle(GetJournalWindowsQuery query, CancellationToken ct)
    {
        var rows = await unit.AuthorityWindows.ListAsync(q => q.Where(x => x.Purpose == "inventory-consumption").OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip(query.Page * 50).Take(51).Select(x => new JournalWindowResponse(x.Id, x.DeviceId, x.Reference, x.Purpose, x.JournalSequence, x.JournalHash, x.SettlementId, x.ExpiresAt)), ct).ConfigureAwait(false);

        return AppResponses.Success(new PageResponse<JournalWindowResponse>(rows.Take(50).ToArray(), rows.Count > 50));
    }
    private async Task<StockAuthorityWindow?> DeviceWindow(JournalDeviceProof proof, string action, string hash, DateTimeOffset now, CancellationToken ct, string? frame = null)
    {
        if (!crypto.Configured || !crypto.VerifyChallenge(tenant.TenantId,
            new DownloadAllocationsRequest(proof.DeviceId, proof.InstallationId, 0, proof.Challenge, proof.Signature, proof.WindowId), now))
        {
            return null;
        }

        var window = await unit.AuthorityWindows.FirstOrDefaultAsync(x => x.Id == proof.WindowId && x.Purpose == "inventory-consumption", ct).ConfigureAwait(false);
        var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == proof.DeviceId && x.RevokedAt == null && x.InstallationId == proof.InstallationId, ct).ConfigureAwait(false);

        if (window is null || till?.PublicKey is null || window.DeviceId != till.Id || window.InstallationId != proof.InstallationId || till.BranchId != window.BranchId
            || !InventoryJournalProtocol.VerifyText(till.PublicKey, proof.Signature, frame ?? InventoryJournalProtocol.DeviceFrame(tenant.TenantId, proof, action, hash))
            || !await unit.Branches.AnyAsync(x => x.Id == window.BranchId && x.IsActive && x.LegalOwnerId == window.LegalOwnerId, ct).ConfigureAwait(false))
        {
            return null;
        }

        return window;
    }
    private string ProofHash(JournalDeviceProof proof, string action, string hash)
    {
        return InventoryJournalProtocol.TextHash(InventoryJournalProtocol.DeviceFrame(tenant.TenantId, proof, action, hash));
    }

    private async Task<AppResponse<JournalSignedResponse>> State(StockAuthorityWindow window, DateTimeOffset now, string requestHash, CancellationToken ct)
    {
        var authorities = await unit.OfflineStaffAuthorities.ListAsync(q => q.Where(x => x.WindowId == window.Id).OrderBy(x => x.Id).Take(51), ct).ConfigureAwait(false);
        var ids = authorities.Select(x => x.AssignmentId).Distinct().ToArray();
        var assignments = await unit.OfflineStaffAssignments.ListAsync(q => q.Where(x => ids.Contains(x.Id)).Take(51), ct).ConfigureAwait(false);

        if (authorities.Count > 50 || assignments.Count != ids.Length || authorities.Any(x => !crypto.VerificationKeys.ContainsKey(x.KeyId)))
        {
            return Fail<JournalSignedResponse>("Staff verification evidence is unavailable.");
        }

        var revocations = assignments.ToDictionary(x => x.Id, x => x.RevokedAt);
        var grantStates = await GrantStates(window, now, ct).ConfigureAwait(false);

        if (grantStates is null)
        {
            return Fail<JournalSignedResponse>("The inventory grant state exceeds its supported bounds.");
        }

        var states = authorities.Select(x => new JournalAuthorityState(new StockSignedEnvelope(x.KeyId, x.Payload, x.Signature), revocations[x.AssignmentId])).ToArray();
        StockSignedEnvelope? receipt = null;

        if (window.SettlementId is Guid id)
        {
            var row = await unit.StockWindowSettlements.FirstOrDefaultAsync(x => x.Id == id && x.WindowId == window.Id, ct).ConfigureAwait(false);

            if (row is null || !crypto.VerificationKeys.ContainsKey(row.KeyId))
            {
                return Fail<JournalSignedResponse>("Settlement verification evidence is unavailable.");
            }

            receipt = new StockSignedEnvelope(row.KeyId, row.Payload, row.Signature);
        }
        return AppResponses.Success(new JournalSignedResponse(crypto.Sign(new JournalWatermarkPayload(1, "inventory-journal-watermark", tenant.TenantId,
            window.BranchId, window.DeviceId, window.InstallationId, window.Id, window.JournalSequence, window.JournalHash, now, states, receipt, requestHash, grantStates)), crypto.VerificationKeys));
    }
    public Task<AppResponse<JournalSignedResponse>> Handle(InspectInventoryJournalCommand command, CancellationToken ct)
    {
        return Write(async () =>
    {
        var now = Now();
        var window = await DeviceWindow(command.Request, "inspect", "inspect", now, ct).ConfigureAwait(false);
        return window is null ? Fail<JournalSignedResponse>("Current device proof could not be verified.") : await State(window, now, ProofHash(command.Request, "inspect", "inspect"), ct).ConfigureAwait(false);
    }, ct);
    }
}
