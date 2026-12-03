using LP.Application.Features.Operations.StockAuthority;
using LP.Domain.Features.Operations.StockAuthority.Entities;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.StockJournal.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
namespace LP.Application.Features.Operations.StockJournal;

internal sealed partial class StockJournalHandler
{
    public Task<AppResponse<JournalSignedResponse>> Handle(UploadInventoryJournalCommand command, CancellationToken ct)
    {
        return Write(async () =>
    {
        var request = command.Request;
        var parsed = request.Entries.Select(wire => (Wire: wire, Payload: InventoryJournalProtocol.Decode<InventoryJournalPayload>(wire.Payload))).ToArray();

        if (parsed.Any(x => x.Payload is null))
        {
            return Fail<JournalSignedResponse>("A journal payload is invalid. Local evidence must be retained.");
        }

        var rows = parsed.Select(x => (x.Wire, Payload: x.Payload!, Hash: InventoryJournalProtocol.EntryHash(x.Wire))).ToArray();

        if (rows.Select(x => x.Payload.OperationId).Distinct().Count() != rows.Length)
        {
            return Fail<JournalSignedResponse>("A batch cannot repeat an operation identity.");
        }

        var now = Now();
        var window = await DeviceWindow(request.Proof, "upload", InventoryJournalProtocol.BatchHash(request.Entries), now, ct).ConfigureAwait(false);

        if (window is null)
        {
            return Fail<JournalSignedResponse>("Current installation proof could not be verified.");
        }

        var preflight = await State(window, now, ProofHash(request.Proof, "upload", InventoryJournalProtocol.BatchHash(request.Entries)), ct).ConfigureAwait(false);

        if (!preflight.IsSuccess)
        {
            return preflight;
        }

        var opIds = rows.Select(x => x.Payload.OperationId).ToArray();
        var existing = await unit.StockConsumptionEntries.ListAsync(q => q.Where(x => opIds.Contains(x.Id)), ct).ConfigureAwait(false);
        var prior = existing.ToDictionary(x => x.Id);
        var additions = rows.Where(x => !prior.ContainsKey(x.Payload.OperationId)).ToArray();

        foreach (var row in rows.Where(x => prior.ContainsKey(x.Payload.OperationId)))
        {
            var accepted = prior[row.Payload.OperationId];

            if (accepted.WindowId != window.Id || accepted.Payload != row.Wire.Payload || accepted.Signature != row.Wire.Signature)
            {
                return Fail<JournalSignedResponse>("An operation identity already has different evidence.");
            }
        }

        if (additions.Length == 0)
        {
            return preflight;
        }

        if (window.ClosedAt.HasValue || await TakenAny(additions.Select(x => x.Payload.OperationId).ToArray(), ct).ConfigureAwait(false))
        {
            return Fail<JournalSignedResponse>("The journal is closed or an operation identity is already in use.");
        }

        var references = additions.Select(x => x.Payload.Reference?.Trim()).ToArray();

        if (references.Any(string.IsNullOrWhiteSpace) || references.Distinct(StringComparer.Ordinal).Count() != references.Length
            || await unit.StockConsumptionEntries.AnyAsync(x => x.WindowId == window.Id && references.Contains(x.Reference), ct).ConfigureAwait(false))
        {
            return Fail<JournalSignedResponse>("A use reference is already committed. Check the retained entry rather than creating it again.");
        }

        var allocations = await unit.StockAllocations.ListAsync(q => q.Where(x => x.WindowId == window.Id).OrderBy(x => x.Id).Take(5001), ct).ConfigureAwait(false);

        if (allocations.Count is < 1 or > 5000 || !await unit.StockLedger.IsAllocationStockConsistentAsync(window.Id, ct).ConfigureAwait(false))
        {
            return Fail<JournalSignedResponse>("Stock, ledger and held quantities do not reconcile.");
        }

        var grants = allocations.ToDictionary(x => x.Id);
        var batchIds = allocations.Select(x => x.BatchId).Distinct().ToArray();
        var recalled = await unit.StockBatches.ListAsync(q => q.Where(x => batchIds.Contains(x.Id) && x.RecalledAt != null)
            .Select(x => new { x.Id, x.RecalledAt }), ct).ConfigureAwait(false);

        var cutoffs = recalled.ToDictionary(x => x.Id, x => x.RecalledAt!.Value);
        var used = allocations.ToDictionary(x => x.Id, x => x.ConsumedQuantity);
        var permitIds = additions.Select(x => x.Payload.AuthorityId).Distinct().ToArray();
        var permits = await unit.OfflineStaffAuthorities.ListAsync(q => q.Where(x => x.WindowId == window.Id && permitIds.Contains(x.Id)), ct).ConfigureAwait(false);
        var staff = permits.ToDictionary(x => x.Id);
        var assignmentIds = permits.Select(x => x.AssignmentId).Distinct().ToArray();
        var assignments = await unit.OfflineStaffAssignments.ListAsync(q => q.Where(x => assignmentIds.Contains(x.Id)), ct).ConfigureAwait(false);
        var membership = assignments.ToDictionary(x => x.Id);
        var balances = await unit.StockLedger.ReadAllocationBalancesAsync(window.Id, ct).ConfigureAwait(false);
        var positions = balances.ToDictionary(x => (x.LocationId, x.BatchId));
        var quantities = balances.ToDictionary(x => (x.LocationId, x.BatchId), x => x.Quantity);
        var snapshots = new Dictionary<Guid, StockAllocationPayload>();
        var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == window.DeviceId, ct).ConfigureAwait(false);
        var keyHash = StockAuthorityProof.KeyHash(till!.PublicKey!);
        var sequence = window.JournalSequence;
        var hash = window.JournalHash;
        var last = await unit.StockConsumptionEntries.FirstOrDefaultAsync(x => x.WindowId == window.Id && x.Sequence == sequence, ct).ConfigureAwait(false);
        var occurred = last?.OccurredAt ?? window.StartsAt.AddMilliseconds(-1);
        // Simulate every entry against local dictionaries before touching tracked entities. Rejections have no partial effects.
        foreach (var row in additions)
        {
            var p = row.Payload;

            if (p.SchemaVersion != 1 || p.Purpose != "inventory-quantity-use" || p.OperationId == Guid.Empty || p.TenantId != tenant.TenantId
                || p.WindowId != window.Id || p.BranchId != window.BranchId || p.DeviceId != window.DeviceId || p.InstallationId != window.InstallationId
                || p.Sequence != sequence + 1 || p.Sequence > 10000 || p.PreviousHash != hash || p.OccurredAt.Offset != TimeSpan.Zero
                || p.OccurredAt < occurred || p.OccurredAt > now.AddMinutes(2) || string.IsNullOrWhiteSpace(p.Reference) || p.Reference.Length > 100
                || p.Lines is not { Count: >= 1 and <= 20 } || p.Lines.Any(x => x is null || x.Quantity is < 1 or > 1000000000)
                || !staff.TryGetValue(p.AuthorityId, out var permit) || !membership.TryGetValue(permit.AssignmentId, out var assignment))
            {
                return Fail<JournalSignedResponse>("Journal scope, sequence or staff evidence is invalid. Keep the local record for review.");
            }

            var authorization = InventoryJournalProtocol.ReadSigned<OfflineStaffAuthorityPayload>(new StockSignedEnvelope(permit.KeyId, permit.Payload, permit.Signature), crypto.VerificationKeys);

            if (authorization is null || authorization.SchemaVersion != 1 || authorization.Purpose != "offline-inventory-staff" || authorization.PolicyVersion != "inventory-12h-v1"
                || authorization.Id != permit.Id || authorization.WindowId != window.Id || authorization.TenantId != tenant.TenantId || authorization.BranchId != window.BranchId
                || authorization.DeviceId != window.DeviceId || authorization.InstallationId != window.InstallationId || authorization.ActorId != permit.ActorId
                || authorization.AssignmentId != assignment.Id || assignment.ActorId != permit.ActorId || assignment.BranchId != window.BranchId
                || authorization.PublicKey != permit.PublicKey || authorization.IssuedAt != permit.IssuedAt || authorization.ExpiresAt != permit.ExpiresAt
                || p.OccurredAt < permit.IssuedAt || p.OccurredAt >= permit.ExpiresAt || (assignment.RevokedAt.HasValue && p.OccurredAt >= assignment.RevokedAt.Value)
                || !InventoryJournalProtocol.Verify(permit.PublicKey, row.Wire.Signature, Convert.FromBase64String(row.Wire.Payload)))
            {
                return Fail<JournalSignedResponse>("Historical staff authorization could not be verified.");
            }

            foreach (var line in p.Lines.GroupBy(x => x.GrantId).Select(g => new JournalLine(g.Key, g.Sum(x => x.Quantity))))
            {
                if (!grants.TryGetValue(line.GrantId, out var grant) || line.Quantity > grant.Quantity - used[grant.Id])
                {
                    return Fail<JournalSignedResponse>("Consumption exceeds its own remaining stock authority.");
                }

                if (!snapshots.TryGetValue(grant.Id, out var budget))
                {
                    budget = InventoryJournalProtocol.ReadSigned<StockAllocationPayload>(new StockSignedEnvelope(grant.KeyId, grant.Payload, grant.Signature), crypto.VerificationKeys);

                    if (budget is null || budget.SchemaVersion != 1 || budget.Purpose != "inventory-consumption" || !budget.HasSupportedInventoryTerms()
                        || budget.GrantId != grant.Id || budget.WindowId != window.Id || budget.TenantId != tenant.TenantId || budget.LegalOwnerId != window.LegalOwnerId
                        || budget.BranchId != window.BranchId || budget.DeviceId != window.DeviceId || budget.InstallationId != window.InstallationId || budget.DeviceKeyHash != keyHash
                        || budget.LocationId != grant.LocationId || budget.BatchId != grant.BatchId || budget.Quantity != grant.Quantity
                        || budget.IssuedAt != grant.IssuedAt || budget.ExpiresAt != grant.ExpiresAt)
                    {
                        return Fail<JournalSignedResponse>("The original consumable grant could not be verified.");
                    }

                    snapshots[grant.Id] = budget;
                }

                if (line.Quantity % (budget.SupplyIncrement ?? 1) != 0)
                {
                    return Fail<JournalSignedResponse>("The signed grant requires an exact sealed-container or supply pack multiple.");
                }

                var issuedFloor = new DateTimeOffset(grant.IssuedAt.Ticks - grant.IssuedAt.Ticks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);

                if (p.OccurredAt < issuedFloor || p.OccurredAt >= grant.ExpiresAt || (grant.RevokedAt.HasValue && p.OccurredAt >= grant.RevokedAt.Value))
                {
                    return Fail<JournalSignedResponse>("The journal was captured outside its stock authority lifetime.");
                }

                if (cutoffs.TryGetValue(grant.BatchId, out var recall) && p.OccurredAt >= recall)
                {
                    return Fail<JournalSignedResponse>("Inventory use overlaps a batch recall. Keep the signed entry for review.");
                }

                var pair = (grant.LocationId, grant.BatchId);

                if (!quantities.TryGetValue(pair, out var quantity) || line.Quantity > quantity)
                {
                    return Fail<JournalSignedResponse>("Physical quantity does not cover the journal.");
                }

                quantities[pair] -= line.Quantity;
                used[grant.Id] += line.Quantity;
            }
            sequence = p.Sequence;
            hash = row.Hash;
            occurred = p.OccurredAt;
        }

        var changedBalances = new HashSet<(Guid LocationId, Guid BatchId)>();

        foreach (var row in additions)
        {
            var p = row.Payload;
            var permit = staff[p.AuthorityId];
            await unit.StockConsumptionEntries.CreateAsync(new StockConsumptionEntry(p.OperationId, window.Id, permit.Id, p.Sequence,
                p.PreviousHash, row.Hash, p.Reference, row.Wire.Payload, row.Wire.Signature, permit.ActorId, p.OccurredAt, now)
            {
                TenantId = tenant.TenantId
            }, ct).ConfigureAwait(false);

            await unit.InventoryEvents.CreateAsync(new InventoryEvent(p.OperationId, "OfflineInventoryConsumed", window.Id, row.Wire.Payload,
                permit.ActorId, p.OccurredAt)
            {
                TenantId = tenant.TenantId
            }, ct).ConfigureAwait(false);

            foreach (var line in p.Lines.GroupBy(x => x.GrantId).Select(g => new JournalLine(g.Key, g.Sum(x => x.Quantity))))
            {
                var grant = grants[line.GrantId];
                var snapshot = snapshots[grant.Id];
                grant.Consume(line.Quantity);
                changedBalances.Add((grant.LocationId, grant.BatchId));
                await unit.StockAllocations.UpdateAsync(grant, ct).ConfigureAwait(false);

                if (!positions[(grant.LocationId, grant.BatchId)].Apply(-line.Quantity))
                {
                    throw new InvalidOperationException("Validated inventory position changed inside its transaction.");
                }
            }

            foreach (var pair in p.Lines.GroupBy(x => (grants[x.GrantId].LocationId, grants[x.GrantId].BatchId)))
            {
                var snapshot = snapshots[pair.First().GrantId];
                await unit.StockMovements.CreateAsync(new StockMovement(p.OperationId, window.LegalOwnerId, pair.Key.LocationId, pair.Key.BatchId,
                    -pair.Sum(x => x.Quantity), snapshot.ProductName, snapshot.BaseUnit, null, permit.ActorId, p.OccurredAt)
                {
                    TenantId = tenant.TenantId
                }, ct).ConfigureAwait(false);
            }
            window.AdvanceJournal(p.Sequence, p.PreviousHash, row.Hash);
        }

        foreach (var balance in changedBalances.Select(pair => positions[pair]))
        {
            await unit.StockBalances.UpdateAsync(balance, ct).ConfigureAwait(false);
        }

        await unit.AuthorityWindows.UpdateAsync(window, ct).ConfigureAwait(false);
        var result = Rewatermark(preflight.Data!, window);
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return result;
    }, ct);
    }

    private AppResponse<JournalSignedResponse> Rewatermark(JournalSignedResponse state, StockAuthorityWindow window, StockSignedEnvelope? settlement = null)
    {
        var payload = InventoryJournalProtocol.Decode<JournalWatermarkPayload>(state.Envelope.Payload)!;
        return AppResponses.Success(new JournalSignedResponse(crypto.Sign(payload with
        {
            AcceptedSequence = window.JournalSequence,
            AcceptedHash = window.JournalHash,
            Settlement = settlement ?? payload.Settlement
        }), state.VerificationKeys));
    }
    public Task<AppResponse<JournalSignedResponse>> Handle(SettleInventoryWindowCommand command, CancellationToken ct)
    {
        return Write(async () =>
    {
        var r = command.Request;
        var now = Now();
        var window = await DeviceWindow(r.Proof, "settle", InventoryJournalProtocol.SettlementHash(r), now, ct).ConfigureAwait(false);

        if (window is null)
        {
            return Fail<JournalSignedResponse>("Current installation proof could not be verified.");
        }

        var canonical = InventoryJournalProtocol.SettlementHash(r);
        var previous = await unit.StockWindowSettlements.FirstOrDefaultAsync(x => x.Id == r.OperationId, ct).ConfigureAwait(false);

        if (previous is not null)
        {
            return previous.WindowId == window.Id && previous.Canonical == canonical
                    ? await State(window, now, ProofHash(r.Proof, "settle", InventoryJournalProtocol.SettlementHash(r)), ct).ConfigureAwait(false) : Fail<JournalSignedResponse>("This settlement identity has different content.");
        }

        if (window.ClosedAt.HasValue || window.JournalSequence != r.FinalSequence || window.JournalHash != r.FinalHash
            || await TakenAny([r.OperationId], ct).ConfigureAwait(false))
        {
            return Fail<JournalSignedResponse>("The confirmed journal watermark does not match the frozen window.");
        }

        var allocations = await unit.StockAllocations.ListAsync(q => q.Where(x => x.WindowId == window.Id).OrderBy(x => x.Id).Take(5001), ct).ConfigureAwait(false);

        if (allocations.Count is < 1 or > 5000 || allocations.Count != r.AllocationCount
            || StockBudgetReturnProtocol.Manifest(allocations.Select(x => x.Id)) != r.ManifestHash
            || !await unit.StockLedger.IsAllocationStockConsistentAsync(window.Id, ct).ConfigureAwait(false))
        {
            return Fail<JournalSignedResponse>("The complete grant manifest or physical stock no longer matches. Keep the source frozen.");
        }
        // A settlement must never release a budget or a future policy mixed into a consumable window.
        var till = await unit.Tills.FirstOrDefaultAsync(x => x.Id == window.DeviceId, ct).ConfigureAwait(false);
        var keyHash = StockAuthorityProof.KeyHash(till!.PublicKey!);

        foreach (var grant in allocations)
        {
            var payload = InventoryJournalProtocol.ReadSigned<StockAllocationPayload>(new StockSignedEnvelope(grant.KeyId, grant.Payload, grant.Signature), crypto.VerificationKeys);

            if (payload is null || payload.Purpose != "inventory-consumption" || !payload.HasSupportedInventoryTerms()
                || payload.GrantId != grant.Id || payload.WindowId != window.Id || payload.TenantId != tenant.TenantId || payload.Quantity != grant.Quantity || payload.SchemaVersion != 1 || payload.LegalOwnerId != window.LegalOwnerId
                || payload.BranchId != window.BranchId || payload.DeviceId != window.DeviceId || payload.InstallationId != window.InstallationId
                || payload.DeviceKeyHash != keyHash || payload.LocationId != grant.LocationId || payload.BatchId != grant.BatchId
                || payload.IssuedAt != grant.IssuedAt || payload.ExpiresAt != grant.ExpiresAt)
            {
                return Fail<JournalSignedResponse>("Only intact consumable inventory grants can settle this window.");
            }
        }
        var preflight = await State(window, now, ProofHash(r.Proof, "settle", InventoryJournalProtocol.SettlementHash(r)), ct).ConfigureAwait(false);

        if (!preflight.IsSuccess)
        {
            return preflight;
        }

        var receipt = crypto.Sign(new StockSettlementReceiptPayload(1, "inventory-window-settlement", r.OperationId, tenant.TenantId,
                    window.BranchId, window.DeviceId, window.InstallationId, window.Id, r.ManifestHash, r.AllocationCount, r.FinalSequence, r.FinalHash, now));

        await unit.StockWindowSettlements.CreateAsync(new StockWindowSettlement(r.OperationId, window.Id, canonical, r.ManifestHash,
            r.AllocationCount, r.FinalSequence, r.FinalHash, window.DeviceId.ToString("D"), now, receipt.KeyId, receipt.Payload, receipt.Signature)
        {
            TenantId = tenant.TenantId
        }, ct).ConfigureAwait(false);

        window.CloseAfterSettlement(r.OperationId, window.DeviceId.ToString("D"), now);
        await unit.AuthorityWindows.UpdateAsync(window, ct).ConfigureAwait(false);
        var result = Rewatermark(preflight.Data!, window, receipt);
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return result;
    }, ct);
    }
}
