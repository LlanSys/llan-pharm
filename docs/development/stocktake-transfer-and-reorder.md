# Stocktake, transfer discrepancies and reorder proposals

Implementation milestone M9.4 for the Kenya pharmacy-chain pilot. Open **Catalog & Stock** in the connected administration workspace. The API uses the existing Core entitlement, chain administration MFA, and tenant-derived Operations scope. Reading requires `stock.view`. Counting requires `stock.manage`, transfer custody requires `stock.transfer`, and independent review requires `stock.approve`.

## Count by location and batch

1. Select the location, a unique count reference, and every identified batch to include in this count. Include an expected empty batch if it is in scope. A session handles up to 100 batches. Split larger physical inventories into documented count scopes. Only one count at a time stays open for a location.
2. Opening captures the ledger-backed cutoff and starts an observation checkpoint. The count screen and count API withhold ledger quantities until submission. Counters enter base quantities from physical observation, including zero. Usual stock and ledger screens remain available to actors who separately have permission to use them.
3. If a movement posts after the checkpoint and before submission, refresh the checkpoint and recount the scoped batches. Even movements that net to zero invalidate that observation. Counts compare immutable per-batch movement totals under the tenant transaction, so clock precision and timestamps reported by offline tills cannot hide intervening postings.
4. The submitted count reveals original cutoff stock, net movement to the observation, expected and observed quantity, and the resulting variance. A different authorized reviewer supplies a reason code for each nonzero variance and enters review evidence. Available reason codes cover prior count error, unrecorded movement, damage, and unexplained variance. Approval applies the variance to the latest stock rather than replacing that stock with an earlier physical reading.
5. A reviewer may close a draft or submitted count without adjustment, with evidence. The app retains the count, disposition, and actors. The ledger and projection must reconcile. Outstanding offline allocations for the counted batches prevent opening, observing, and approval until settled. Stock movements may continue. A standalone count adjustment at the location waits for the open session to close so two count paths cannot correct the same physical difference concurrently.

A zero-variance approval retains its review without a movement. Positive changes into available stock must still meet storage eligibility. Negative stock and overflow block approval. Use the existing quarantine workflows for stock that is physically held and ineligible. The review posts quantity to the Operations ledger. Financial valuation remains with M13.

## Dispatch and resolve transfer shortages

After independent transfer approval, issue the full approved quantity or dispatch the quantities actually shipped per batch. A transfer retains one dispatch. Unshipped stock stays at the source and a subsequent shipment needs its own transfer. The existing receipt flow credits only the selected eligible destination or a quarantine location in its branch. Physically received damaged units belong in quarantine.

Report missing quantities against issued, unreceived custody. A reported shortage remains part of transit and is held from ordinary receipt until a different authorized actor reviews it. A reviewer can return it to receivable transit for an actual receipt, or confirm the quantity as transit loss with evidence. Neither decision adds stock to a destination. The screen shows requested, dispatched, received, disputed, lost, and remaining transit quantities. Dispatched equals received plus confirmed loss plus remaining transit. Replays preserve custody and the original evidence. Existing transfers issued under the earlier schema retain their full-issue quantities.

## Calculate a location reorder proposal

Select an active available location and current approved product. Enter the minimum and target in base units for this assessment. When available stock plus eligible undisputed inbound is below the minimum, the proposal reaches the target and rounds up to the current reviewed supply multiple. Available stock subtracts per-batch till reservations. Ineligible or disputed inbound, unissued transfers, and unposted receipt drafts appear separately so a buyer can assess them. Unposted documents and unissued plans contribute no confirmed supply to the calculation.

The view gives the check time, latest recorded settlement or return, and open and expired consumable till windows. Any open consumable window in the branch withholds the numerical proposal because local till activity can still arrive. The same applies when the ledger disagrees with the stock projection or a required container count is unreviewed. The inputs belong to this estimate. A procurement policy, supplier orders, and supplier confirmation are part of M12. A proposal has no purchasing or stock effect.

## Persistence and verification

The Operations PostgreSQL migration `InventoryReviewAndCustody` adds retained count and discrepancy records, scoped indexes and foreign keys, and the explicit dispatch, disputed, and loss quantities. Existing transfers use the earlier approved quantity when no explicit dispatch quantity is recorded. The downgrade refuses to discard a count, discrepancy, or partial dispatch. Plan upgrades with the existing database backup and deployment procedure.

Locally verified on 2026-12-02: solution build, unit (345), architecture (72) and integration tests pass, including the inventory review suite and browser acceptance in Microsoft Edge. Signed-in branch staff acceptance, procurement, and valuation remain open.
