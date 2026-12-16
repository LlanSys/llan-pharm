using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Stock;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Stock;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Stock.Enums;
using LP.Domain.Features.Operations.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    private const int FeedPage = 200;
    private const int FeedPagesPerRun = 10;
    private const int ItemsPerRun = 200;

    /// <summary>
    /// Events committed in Operations just before a read can still be invisible to it. The cursor stays this far behind
    /// the clock, and anything read twice in that window is recognised by its source key.
    /// </summary>
    private static readonly TimeSpan FeedSettle = TimeSpan.FromSeconds(30);

    private const string WaitingReason = "Waiting for an earlier stock posting of the same product to be resolved.";
    private const string NoBookReason = "This legal owner has no set of books. Create its books to post its stock.";

    public async Task<AppResponse<StockPostingRunResponse>> Handle(ProcessStockPostingsCommand request, CancellationToken ct)
    {
        var received = await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockStockValuationAsync(ct).ConfigureAwait(false);
            return await IntakeAsync(ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);

        var open = await unit.StockPostings.ListAsync(query => query
            .Where(item => item.Status == StockPostingStatus.Pending || item.Status == StockPostingStatus.Failed)
            .OrderBy(item => item.RecordedAt).ThenBy(item => item.Id)
            .Take(ItemsPerRun), ct).ConfigureAwait(false);
        // The list is read without tracking; each item is read again, tracked, inside its own transaction.
        var blocked = new HashSet<(Guid Owner, Guid Product)>();
        int posted = 0, ignored = 0, failed = 0, waiting = 0;

        foreach (var queued in open)
        {
            var keys = queued.Lines.Select(line => (queued.LegalOwnerId, line.ProductId)).Distinct().ToArray();

            if (keys.Any(blocked.Contains))
            {
                waiting++;

                if (queued.Status != StockPostingStatus.Pending || queued.StatusReason != WaitingReason)
                {
                    await unit.ExecuteInTransactionAsync(async () =>
                    {
                        var held = await unit.StockPostings.FindByIdAsync(queued.Id, ct).ConfigureAwait(false);

                        if (held is { IsOpen: true })
                        {
                            held.Wait(WaitingReason, Actor, Now);
                        }

                        return true;
                    }, ct).ConfigureAwait(false);
                }

                continue;
            }

            var status = await unit.ExecuteInTransactionAsync(async () =>
            {
                await unit.LockStockValuationAsync(ct).ConfigureAwait(false);
                var item = await unit.StockPostings.FindByIdAsync(queued.Id, ct).ConfigureAwait(false);
                return item is null ? queued.Status : await PostQueuedAsync(item, ct).ConfigureAwait(false);
            }, ct).ConfigureAwait(false);

            switch (status)
            {
                case StockPostingStatus.Posted:
                    posted++;
                    break;
                case StockPostingStatus.Ignored:
                    ignored++;
                    break;
                default:
                    failed++;
                    foreach (var key in keys)
                    {
                        blocked.Add(key);
                    }

                    break;
            }
        }

        return AppResponses.Success(new StockPostingRunResponse(received, posted, ignored, failed, waiting));
    }

    public async Task<AppResponse<Guid>> Handle(SupplyStockCostCommand request, CancellationToken ct)
    {
        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockStockValuationAsync(ct).ConfigureAwait(false);
            var item = await unit.StockPostings.FindByIdAsync(request.ItemId, ct).ConfigureAwait(false);

            if (item is null)
            {
                return Fail("Stock posting not found.");
            }

            if (item.Status != StockPostingStatus.Failed || item.StatusReason != ValuationErrors.UnknownCost)
            {
                return Fail("Only a stock posting that failed for an unknown cost takes a unit cost.");
            }

            return item.SupplyUnitCost(request.Request.ProductId, request.Request.UnitCost, Actor, Now)
                ? AppResponses.Success(item.Id)
                : Fail("This stock posting has no incoming line without a cost for that product.");
        }, ct).ConfigureAwait(false);
    }

    /// <summary>Copies new stock occurrences from the Operations feed into the queue. Idempotent by source kind and key.</summary>
    private async Task<int> IntakeAsync(CancellationToken ct)
    {
        var cursor = await unit.StockFeedCursors.FirstOrDefaultAsync(item => item.TenantId == tenant.TenantId, ct).ConfigureAwait(false);

        if (cursor is null)
        {
            cursor = new StockFeedCursor(Actor) { TenantId = tenant.TenantId };
            await unit.StockFeedCursors.CreateAsync(cursor, ct).ConfigureAwait(false);
        }

        else
        {
            cursor = await unit.StockFeedCursors.FindByIdAsync(cursor.Id, ct).ConfigureAwait(false) ?? cursor;
        }

        var now = Now;
        var position = cursor.Position;
        var received = 0;

        for (var page = 0; page < FeedPagesPerRun; page++)
        {
            var read = await stockFeed.ReadAsync(position, now, FeedPage, ct).ConfigureAwait(false);
            var keys = read.Occurrences.Select(item => item.OperationId.ToString("D")).ToArray();
            var known = (await unit.StockPostings.ListAsync(query => query.Where(item => keys.Contains(item.SourceKey))
                .Select(item => item.SourceKind + "|" + item.SourceKey), ct).ConfigureAwait(false)).ToHashSet(StringComparer.Ordinal);

            foreach (var occurrence in read.Occurrences)
            {
                var key = occurrence.OperationId.ToString("D");

                if (!known.Add(occurrence.Kind + "|" + key))
                {
                    continue;
                }

                var item = new StockPostingItem(occurrence.LegalOwnerId, occurrence.Kind, key, Clip(occurrence.Reference, 100),
                    occurrence.ReasonCode, occurrence.TransferId, occurrence.FromBranchId, occurrence.ToBranchId,
                    occurrence.BusinessDate, occurrence.RecordedAt, Actor)
                {
                    TenantId = tenant.TenantId
                };

                foreach (var line in occurrence.Lines)
                {
                    item.AddLine(line.BranchId, line.ProductId, line.Product, line.BaseUnit, line.Delta, line.UnitCost, line.ReasonCode);
                }

                await unit.StockPostings.CreateAsync(item, ct).ConfigureAwait(false);
                received++;
            }

            position = read.ScannedThrough;

            if (!read.HasMore)
            {
                break;
            }
        }

        // Stay behind the settle window so an occurrence committed late is read on a later run.
        var settled = now - FeedSettle;
        cursor.Advance(position < settled ? position : settled, Actor, now);
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return received;
    }

    /// <summary>
    /// Values one queued occurrence and posts its journal, in the caller's transaction under the stock lock. Nothing is
    /// changed until both the valuation and the journal are accepted; a refusal only records why.
    /// </summary>
    private async Task<StockPostingStatus> PostQueuedAsync(StockPostingItem item, CancellationToken ct)
    {
        if (!item.IsOpen)
        {
            return item.Status;
        }

        var located = await unit.Books.FirstOrDefaultAsync(row => row.LegalOwnerId == item.LegalOwnerId, ct).ConfigureAwait(false);

        if (located is null)
        {
            item.MarkFailed(NoBookReason, Actor, Now);
            return item.Status;
        }

        await unit.LockBookAsync(located.Id, ct).ConfigureAwait(false);
        // Posting takes the book's next journal number, so the book must be tracked.
        var book = (await BookAsync(located.Id, ct).ConfigureAwait(false))!;
        var plan = await PlanAsync(item, ct).ConfigureAwait(false);

        if (plan.Error is not null)
        {
            item.MarkFailed(plan.Error, Actor, Now);
            return item.Status;
        }

        Guid? journalId = null;

        if (plan.Ignore is null && plan.Lines.Length == 0)
        {
            plan.IgnoreWith("Zero value: the stock moved, but there is nothing to post.");
        }

        if (plan.Ignore is null)
        {
            var posting = new PostingRequest(item.LegalOwnerId, item.SourceKind, item.SourceKey, item.TransactionDate,
                Narration(item), plan.Lines);

            var posted = await PostAutomaticAsync(book, posting, ct).ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                item.MarkFailed(posted.Message ?? "The ledger refused the posting.", Actor, Now);
                return item.Status;
            }

            journalId = posted.Data;
        }

        await ApplyAsync(item, plan, ct).ConfigureAwait(false);

        if (plan.Ignore is null)
        {
            item.MarkPosted(journalId, plan.Total, Actor, Now);
        }
        else
        {
            item.MarkIgnored(plan.Ignore, plan.Total, Actor, Now);
        }

        return item.Status;
    }

    private async Task<StockPlan> PlanAsync(StockPostingItem item, CancellationToken ct)
    {
        var products = item.Lines.Select(line => line.ProductId).Distinct().ToArray();
        var valuations = (await unit.ProductValuations.ListAsync(query => query.Where(row => row.LegalOwnerId == item.LegalOwnerId
            && products.Contains(row.ProductId)), ct).ConfigureAwait(false)).ToDictionary(row => row.ProductId);

        var lots = item.TransferId is { } transferId
            ? (await unit.TransitLots.ListAsync(query => query.Where(row => row.TransferId == transferId && products.Contains(row.ProductId)), ct)
                .ConfigureAwait(false)).ToDictionary(row => row.ProductId)
            : [];

        var plan = new StockPlan(valuations.ToDictionary(pair => pair.Key, pair => pair.Value.State), lots);

        switch (item.SourceKind)
        {
            case StockOccurrenceKinds.OpeningStock:
            case StockOccurrenceKinds.StockReceipt:
                var contra = item.SourceKind == StockOccurrenceKinds.OpeningStock
                    ? PostingRoles.OpeningBalanceEquity
                    : PostingRoles.GoodsReceivedNotInvoiced;

                foreach (var line in item.Lines)
                {
                    if (line.Delta <= 0)
                    {
                        return plan.Refuse("Opening stock and receipts only add stock.");
                    }

                    if (line.EffectiveUnitCost is null)
                    {
                        return plan.Refuse(ValuationErrors.UnknownCost);
                    }

                    if (!plan.Add(line, line.EffectiveUnitCost, PostingRoles.Inventory, line.BranchId, contra, null))
                    {
                        return plan;
                    }
                }

                return plan;
            case StockOccurrenceKinds.StockAdjustment:
            case StockOccurrenceKinds.StocktakeVariance:
                foreach (var line in item.Lines)
                {
                    var reason = item.SourceKind == StockOccurrenceKinds.StockAdjustment ? item.ReasonCode : line.ReasonCode;

                    if (line.Delta > 0
                        ? !plan.Add(line, line.SuppliedUnitCost, PostingRoles.Inventory, line.BranchId, PostingRoles.StocktakeVariance, line.BranchId)
                        : !plan.Remove(line, LossRole(item.SourceKind, reason), line.BranchId, PostingRoles.Inventory, line.BranchId))
                    {
                        return plan;
                    }
                }

                return plan;
            case StockOccurrenceKinds.TransferIssued:
                foreach (var group in item.Lines.GroupBy(line => (line.ProductId, line.BranchId)))
                {
                    var quantity = -group.Sum(line => line.Delta);

                    if (quantity <= 0 || item.TransferId is null || item.ToBranchId is null)
                    {
                        return plan.Refuse("A transfer issue must take stock out of its sending branch.");
                    }

                    if (!plan.Issue(group.First(), quantity, item.TransferId.Value, item.LegalOwnerId, group.Key.BranchId, item.ToBranchId.Value))
                    {
                        return plan;
                    }
                }

                return plan;
            case StockOccurrenceKinds.TransferReceived:
            case StockOccurrenceKinds.TransferLoss:
                foreach (var group in item.Lines.GroupBy(line => (line.ProductId, line.BranchId)))
                {
                    var quantity = Math.Abs(group.Sum(line => line.Delta));

                    if (!plan.ClearTransit(group.First(), quantity, item.SourceKind == StockOccurrenceKinds.TransferLoss, group.Key.BranchId))
                    {
                        return plan;
                    }
                }

                return plan;
            case StockOccurrenceKinds.OfflineConsumption:
                foreach (var line in item.Lines)
                {
                    if (line.Delta >= 0 || !plan.Remove(line, null, null, null, null))
                    {
                        return plan.Error is null ? plan.Refuse("Offline consumption only takes stock out.") : plan;
                    }
                }

                plan.IgnoreWith($"Cost of sales posts with the sale once sales are built (M10). Cost held: {plan.Total:N2}.");
                return plan;
            case JournalSources.SaleCost:
                foreach (var line in item.Lines)
                {
                    if (!plan.Remove(line, PostingRoles.CostOfSales, line.BranchId, PostingRoles.Inventory, line.BranchId))
                    {
                        return plan;
                    }
                }

                return plan;
            case JournalSources.SaleReturnCost:
                foreach (var line in item.Lines)
                {
                    if (!plan.Add(line, line.SuppliedUnitCost, PostingRoles.Inventory, line.BranchId, PostingRoles.CostOfSales, line.BranchId))
                    {
                        return plan;
                    }
                }

                return plan;
            default:
                return plan.Refuse("This kind of stock occurrence has no posting rule yet.");
        }
    }

    private async Task ApplyAsync(StockPostingItem item, StockPlan plan, CancellationToken ct)
    {
        // Repository lists are not tracked: an existing row is updated explicitly, a new one is created.
        var existing = (await unit.ProductValuations.ListAsync(query => query.Where(row => row.LegalOwnerId == item.LegalOwnerId
            && plan.States.Keys.Contains(row.ProductId)), ct).ConfigureAwait(false)).ToDictionary(row => row.ProductId);

        foreach (var (productId, state) in plan.States)
        {
            var line = item.Lines.First(row => row.ProductId == productId);

            if (!existing.TryGetValue(productId, out var valuation))
            {
                if (state == ValuationState.Empty)
                {
                    continue;
                }

                valuation = new ProductValuation(item.LegalOwnerId, productId, line.Product, line.BaseUnit, Actor) { TenantId = tenant.TenantId };
                await unit.ProductValuations.CreateAsync(valuation, ct).ConfigureAwait(false);
            }

            valuation.Apply(state, line.Product, Actor, Now);

            if (existing.ContainsKey(productId))
            {
                await unit.ProductValuations.UpdateAsync(valuation, ct).ConfigureAwait(false);
            }
        }

        foreach (var (lot, quantity, value, created) in plan.TransitChanges)
        {
            if (quantity > 0)
            {
                lot.Issue(quantity, value, Actor, Now);
            }
            else
            {
                lot.Clear(-quantity, value, Actor, Now);
            }

            if (created)
            {
                await unit.TransitLots.CreateAsync(lot, ct).ConfigureAwait(false);
            }
            else
            {
                await unit.TransitLots.UpdateAsync(lot, ct).ConfigureAwait(false);
            }
        }
    }

    private static string LossRole(string sourceKind, string? reasonCode)
    {
        return reasonCode switch
        {
            StockAdjustmentReasonCodes.Expiry => PostingRoles.StockLossExpiry,
            StockAdjustmentReasonCodes.Damage => PostingRoles.StockLossDamage,
            StockAdjustmentReasonCodes.Theft when sourceKind == StockOccurrenceKinds.StockAdjustment => PostingRoles.StockLossTheft,
            _ => PostingRoles.StocktakeVariance
        };
    }

    private static string Narration(StockPostingItem item)
    {
        var label = item.SourceKind switch
        {
            StockOccurrenceKinds.OpeningStock => "Opening stock",
            StockOccurrenceKinds.StockReceipt => "Stock receipt",
            StockOccurrenceKinds.StockAdjustment => "Stock adjustment" + (item.ReasonCode is null ? "" : $" ({StockAdjustmentReasonCodes.Label(item.ReasonCode).ToLowerInvariant()})"),
            StockOccurrenceKinds.StocktakeVariance => "Stocktake variance",
            StockOccurrenceKinds.TransferIssued => "Transfer issued",
            StockOccurrenceKinds.TransferReceived => "Transfer received",
            StockOccurrenceKinds.TransferLoss => "Transfer loss in transit",
            JournalSources.SaleCost => "Cost of sale",
            JournalSources.SaleReturnCost => "Cost of returned goods",
            _ => item.SourceKind
        };

        return Clip(string.IsNullOrWhiteSpace(item.Reference) ? label : $"{label} {item.Reference}", 500);
    }

    private static string Clip(string text, int length)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= length ? trimmed : trimmed[..length];
    }

    /// <summary>
    /// The planned effect of one occurrence: new valuation states, transit lot changes and ledger lines. Nothing here is
    /// written until the journal is accepted.
    /// </summary>
    private sealed class StockPlan(Dictionary<Guid, ValuationState> states, Dictionary<Guid, StockTransitLot> lots)
    {
        private readonly List<(string Role, Guid? Branch, decimal Debit, decimal Credit)> _postings = [];
        private readonly List<(StockTransitLot Lot, long Quantity, decimal Value, bool Created)> _transit = [];
        private readonly HashSet<Guid> _touched = [];

        public string? Error
        {
            get; private set;
        }
        public string? Ignore
        {
            get; private set;
        }
        public decimal Total
        {
            get; private set;
        }

        public IReadOnlyDictionary<Guid, ValuationState> States =>
            states.Where(pair => _touched.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);

        public IReadOnlyList<(StockTransitLot Lot, long Quantity, decimal Value, bool Created)> TransitChanges => _transit;

        /// <summary>Ledger lines summed by role, branch and side; zero amounts dropped.</summary>
        public PostingLine[] Lines => _postings
            .GroupBy(line => (line.Role, line.Branch, Debit: line.Debit > 0))
            .Select(group => new PostingLine(group.Key.Role, group.Key.Branch, group.Sum(line => line.Debit), group.Sum(line => line.Credit)))
            .Where(line => line.Debit > 0 || line.Credit > 0)
            .ToArray();

        public StockPlan Refuse(string error)
        {
            Error = error;
            return this;
        }

        public void IgnoreWith(string reason)
        {
            Ignore = reason;
        }

        public bool Add(StockPostingLine line, decimal? unitCost, string debitRole, Guid? debitBranch, string creditRole, Guid? creditBranch)
        {
            var result = State(line.ProductId).Add(line.Delta, unitCost);
            return Record(line.ProductId, result, debitRole, debitBranch, creditRole, creditBranch);
        }

        /// <summary>Takes stock out at the average. With no roles the value leaves the subledger without a ledger line.</summary>
        public bool Remove(StockPostingLine line, string? debitRole, Guid? debitBranch, string? creditRole, Guid? creditBranch)
        {
            var result = State(line.ProductId).Remove(-line.Delta);
            return Record(line.ProductId, result, debitRole, debitBranch, creditRole, creditBranch);
        }

        public bool Issue(StockPostingLine line, long quantity, Guid transferId, Guid owner, Guid fromBranch, Guid toBranch)
        {
            var measured = State(line.ProductId).Measure(quantity);

            if (measured.Error is not null)
            {
                Refuse(measured.Error);
                return false;
            }

            var created = !lots.TryGetValue(line.ProductId, out var lot);
            lot ??= new StockTransitLot(owner, transferId, line.ProductId, fromBranch, toBranch, line.CreatedBy) { TenantId = line.TenantId };
            lots[line.ProductId] = lot;
            _transit.Add((lot, quantity, measured.Amount, created));
            return Record(line.ProductId, measured, PostingRoles.InventoryInTransit, null, PostingRoles.Inventory, fromBranch);
        }

        public bool ClearTransit(StockPostingLine line, long quantity, bool lost, Guid branch)
        {
            if (!lots.TryGetValue(line.ProductId, out var lot) || lot.ValueOf(quantity) is not { } value)
            {
                Refuse("The transfer's issue has not been posted for this product, or less was issued than this clears.");
                return false;
            }

            _transit.Add((lot, -quantity, value, false));

            if (!lost)
            {
                Total += value;
                _postings.Add((PostingRoles.Inventory, branch, value, 0m));
                _postings.Add((PostingRoles.InventoryInTransit, null, 0m, value));
                return true;
            }

            var result = State(line.ProductId).RemoveAtValue(quantity, value);
            return Record(line.ProductId, result, PostingRoles.StockLossTheft, branch, PostingRoles.InventoryInTransit, null);
        }

        private ValuationState State(Guid productId)
        {
            return states.TryGetValue(productId, out var state) ? state : ValuationState.Empty;
        }

        private bool Record(Guid productId, ValuationResult result, string? debitRole, Guid? debitBranch, string? creditRole, Guid? creditBranch)
        {
            if (result.Error is not null)
            {
                Refuse(result.Error);
                return false;
            }

            states[productId] = result.State;
            _touched.Add(productId);
            Total += result.Amount;

            if (debitRole is not null && creditRole is not null)
            {
                _postings.Add((debitRole, debitBranch, result.Amount, 0m));
                _postings.Add((creditRole, creditBranch, 0m, result.Amount));
            }

            return true;
        }
    }
}
