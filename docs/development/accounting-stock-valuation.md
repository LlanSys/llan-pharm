# Accounting stock valuation and postings (M13.2)

Phase 2 of the [accounting plan](accounting-plan.md), built on the [ledger core](accounting-ledger-core.md). Committed stock
work in Operations reaches the ledger through a posting queue. A valuation subledger keeps moving weighted average cost
per legal owner and product, and a report reconciles it to the inventory control accounts. Requirements served in part:
SRS-FIN-02 (valuation pool and method; transfers carry cost without revenue) and SRS-FIN-03 (a recoverable finance
exception queue). The cost of a sale or return
joins this queue through the [sales contract](accounting-receivables.md) (M13.6); the sales themselves arrive with M10.

## Flow

1. **Feed (Operations owns it).** `IStockLedgerFeed` reads committed `InventoryEvent`s with their `StockMovement`s in
   `CreatedAt` order and turns them into stock occurrences. One page never splits one timestamp. Kinds:

   | Operations event | Occurrence | Lines |
   | --- | --- | --- |
   | Opening or receipt document posted | `OpeningStock`, `StockReceipt` | Movements with their base-unit cost |
   | Adjustment document posted | `StockAdjustment` | Movements; the document's reason code |
   | Stocktake reviewed | `StocktakeVariance` | Movements; each line's own reason |
   | Transfer issued, transfer received | `TransferIssued`, `TransferReceived` | Movements; source and destination branch |
   | Transfer shortage reviewed with the loss confirmed | `TransferLoss` | The lost quantity, at the receiving branch (no movement) |
   | Offline inventory consumed | `OfflineConsumption` | Movements |

   The business date is the occurrence date in the branch's time zone; it becomes the journal's transaction date.

2. **Intake (Accounting).** Each run reads after the tenant's `StockFeedCursor` and adds a `StockPostingItem` with its
   lines for each new occurrence. A unique (tenant, source kind, source key) index makes intake idempotent. The cursor
   moves to the scanned point, but never past 30 seconds ago, so an occurrence that commits late is still read next run.

3. **Posting.** Open items (Pending and Failed) are worked in recorded order, one transaction each, under the tenant stock
   valuation lock and the book lock. The handler plans first (no changes), then submits the journal through the
   Phase 1 posting contract, then applies the valuation and marks the item Posted or Ignored. If the plan or the journal
   is refused, only the item's status and reason change. When an item fails, later items for the same owner and product
   wait as Pending ("Waiting for an earlier stock posting…") so the average is never computed out of order. Failed items
   retry on every run.

4. **Runs.** `StockPostingWorker` runs every minute for each active workspace on the stamp that has the Accounting module.
   It gets the list from ControlPlane's `IHostedWorkspaceDirectory`. A person with `accounting.post_journals` can also
   press **Process Now**.

## Valuation

`ValuationState` (quantity, value at 2 dp, average cost at 6 dp) is the only arithmetic:

- An increase with a cost adds quantity and value and moves the average. An increase without a cost (adjustments,
  stocktake gains) takes the current average. A product that has never had a cost fails with "This product has no
  cost yet…". A person can enter a unit cost on that exception; it is recorded on the line with their name and time.
- A decrease takes quantity times the average. The last unit takes all remaining value, so rounding never strands a cent.
- Stock can never go below zero in the subledger; such an item fails and names the likely cause.
- The average survives running out, so stock found later is still valued.
- Zero-value occurrences are Ignored with a reason. Offline consumption updates the valuation but posts no journal: it is
  Ignored with the cost held, and cost of sales posts with the sale in M10.

Transfers keep their issue value in a `StockTransitLot` per transfer and product. Receipt and confirmed loss clear the lot
at the value it left with, not at today's average, so the in-transit account clears to zero.

## Posting rules

| Occurrence | Debit | Credit |
| --- | --- | --- |
| Opening stock | `inventory` (branch) | `opening-balance-equity` |
| Receipt | `inventory` (branch) | `grni` (goods received not invoiced) |
| Adjustment or stocktake decrease | Loss by reason: expiry → `stock-loss-expiry`, damage → `stock-loss-damage`, theft (adjustments) → `stock-loss-theft`, otherwise `stocktake-variance` (branch) | `inventory` (branch) |
| Adjustment or stocktake increase | `inventory` (branch) | `stocktake-variance` (branch) |
| Transfer issued | `inventory-in-transit` | `inventory` (sending branch) |
| Transfer received | `inventory` (receiving branch) | `inventory-in-transit` |
| Transfer loss confirmed | `stock-loss-theft` (receiving branch) | `inventory-in-transit` |
| Write-down posted | `stock-write-down` (branch) | `inventory` (branch) |

Lines are grouped by role, branch and side. Journals use source kind = occurrence kind and source key = the Operations
operation id, so a replay returns the same journal. Write-downs use source kind `StockWriteDown`, keyed by the write-down.

## Decisions taken in this phase

- **Adjustment reason codes (Operations).** An adjustment document must carry one of Expiry, Damage, Theft (decreases
  only), Found (increases only) or Correction (either way). A document that moves stock against its code is refused:
  split it. The code picks the loss account. Existing adjustments have no code; they post to stocktake variance.
- **Net realisable value write-down (Accounting).** Maker-checker, like manual journals: `accounting.prepare_journals`
  prepares it, someone else with `accounting.post_journals` posts it. It lowers value and average cost, not quantity. It
  is refused while stock postings for that product are still open, or if it exceeds the product's value.
- **In-transit account.** The plan had transfers posting inventory to inventory directly. Issue and receipt are separate
  events, often on different days, so value in transit sits on new template account 1320 "Stock in transit" (control,
  role `inventory-in-transit`). Books opened before this phase lack the role: their transfers fail visibly until an
  account is mapped under Chart Of Accounts.
- **Branch view.** Owner level reconciles exactly: inventory and in-transit control accounts = subledger value + cost of
  consumption awaiting its sale. A branch is valued at its quantity times the owner's average, so its ledger balance
  drifts from that as the average moves; the branch view shows the drift instead of hiding it.
- **Permissions.** No new permissions: `accounting.view` reads, `accounting.post_journals` processes the queue and enters
  costs, `accounting.prepare_journals` prepares and discards write-downs.

## Model

New Accounting tables, all tenant-filtered with composite tenant keys and all retained facts without delete endpoints:
`StockPosting` with `StockPostingLine`, `ProductValuation` (unique per owner and product, non-negative checks),
`StockTransitLot` (unique per transfer and product), `StockWriteDown` (database check that the poster differs from the
preparer) and `StockFeedCursor` (one per tenant). Operations gains `StockDocument.ReasonCode` and an `InventoryEvent`
(TenantId, CreatedAt) index for the feed. Migrations: `AccountingStockValuation` (Accounting) and
`AdjustmentReasonCodes` (Operations), both additive.

## API and UI

`api/v1/accounting`: `GET books/{id}/stock-postings?status&page`, `POST stock-postings/process`,
`POST stock-postings/{id}/unit-cost`, `GET books/{id}/stock-valuation?branchId`, `GET books/{id}/write-downs`,
`POST write-downs`, `POST write-downs/{id}/post`, `POST write-downs/{id}/discard`.

The `/accounting` page gains three tabs. **Stock Postings** filters by Open, Pending, Failed, Posted or Ignored, shows each
item's lines, reason and attempts, and offers Process Now and Enter Cost. **Stock Valuation** shows the owner or branch
view and the reconciliation lines. **Write-Downs** prepares, posts and discards. Catalog & Stock asks for the adjustment
reason.

## Demo data

`OperationsDemoFixture` (version 2) adds, once, a demo shelf at each branch, three approved retail products (ORS sachets,
a digital thermometer, hand sanitiser), opening stock at both branches, a receipt at Riverside and an expiry adjustment at
Westgate. `AccountingDemoFixture` (version 2) clears the stock tables on reset, runs the queue after building the books,
and leaves a draft write-down of KES 450 on ORS at Westgate for a second person. All names and figures are invented.

## Verification

Run on 2026-12-13 against disposable PostgreSQL (Testcontainers):

- Unit `StockValuationTests` (11): moving average, last unit takes the remainder, average survives running out, unknown
  cost refused, no negative stock, measuring a transfer, write-down limits, transit lots clear at issue value, posted is
  final, supplied cost fills only uncosted increases, write-down maker-checker.
- Integration `AccountingStockValuationTests` (3): opening, receipt and expiry at moving average with the expiry loss
  account; idempotent intake; transfer issue, receipt and confirmed loss through stock in transit; owner reconciliation
  at zero and branch values; uncosted increase failing, a later item for the same product waiting, cost entered and both
  posted; permission denial; write-down maker-checker, limits and journal; tenant isolation of every new endpoint.
- Architecture: one public type per file, retained-fact entities listed, and the worker reads workspaces through a
  ControlPlane contract rather than ControlPlane repositories.
- `WorkspaceOnboardingSupportTests.DemoResetEndsDemoSessionsWithoutChangingCustomerNavigation` now also checks that a
  second reset leaves exactly the four demo stock journals and one draft write-down.

Full Release run: solution build (API and Blazor) succeeded; 456 unit, 76 architecture and 206 integration tests passed
(1 skipped, browser acceptance excluded as in CI). The new tabs compile in Release; they have not yet been exercised in
a browser against the local stack.

## Remaining gates

Matching held consumption cost to its sale (M10 and M16); purchase invoices clearing GRNI with M12 payables;
transfers between legal owners (refused until a rule is approved); a browser pass of the three tabs against the local
stack; and accountant review of the loss-account mapping and the in-transit treatment with a real pilot.
