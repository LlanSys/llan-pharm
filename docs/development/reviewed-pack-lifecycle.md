# Reviewed pack conversions and retirement

M9.1 extends the tenant's existing product packs in **Catalog & Stock**. A pack version has its own identity and an exact integer conversion in its product's approved stock unit. A correction can update the pack name and whole base units per pack. A different commercial barcode or stock unit requires its own reviewed product or pack definition.

## Workflow

1. Open **Changes** for the current pack. A catalog manager proposes a corrected name or factor, or proposes retirement. Record the source and reason.
2. A different person with Catalog Approve checks the proposal and records review evidence. Rejection keeps the current version in use. Approval closes the prior version. A revision publishes its successor immediately, while retirement ends the series.
3. Scan the barcode or select the pack again before entering a new stock document. A quantity of two packs uses the exact conversion on the version selected. If approval changed the pack after a draft was captured, reject the stale draft and recapture the actual count or receipt.
4. Use **Show historical versions** to inspect earlier definitions. Pack changes list the reason, decision and evidence. Existing posted documents retain the entered quantity, factor, stock unit, description and posted movement. New documents also show the captured pack version.

## Persistence and concurrency

The initially registered pack retains ownership of the barcode in that tenant. Successors resolve through that identity, so scans find the one current version and a retired barcode cannot be assigned to a different pack. Product and stock unit follow the original series. Revisions have an independent maker and reviewer, and review of two competing proposals for the same version can publish only one. A stale proposal remains visible and can be rejected. Exact retries return the original proposal or review result.

The [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201145157_ReviewedProductPackLifecycle.cs) adds lineage, approval history and an optional reference from a stock document line to its captured pack. Baseline packs start at version 1. Posting checks the current pack under the same tenant transaction used to approve a revision. Pre-upgrade drafts retain their canonical input and are subject to the same check when that input contains a pack ID. Historical posted receipts retain their captured factor. An upgrade preserves original packs and stock lines. Reverting after publication drops review and lineage data and would expose historical versions to older readers. Reconcile the series before any downgrade.

This slice supplies pack lifecycle evidence for SRS-CAT-02, SRS-CAT-03 and SRS-CAT-07. Effective batch restrictions, recall propagation, FEFO, commercial product lifecycle, container policy and full checkouts stay in their delivery work packages.

## Local verification

The Release build, 345 unit tests, 72 architecture tests and 68 selected Operations and PostgreSQL integration tests passed. Disposable PostgreSQL exercised the migration and the stock API. The focused cases cover concurrent approval, retries, refusal of self-review and stale drafts, continued recognition of posted conversion snapshots, retirement, and tenant-isolated barcode lookup. [Integration tests](../../tests/LP.Tests.Integration/Features/Operations/StockFoundationTests.PackLifecycle.cs).

The connected editor compiled. Signed-in browser acceptance with pharmacy staff and checkout acceptance remain open. [M9 checklist](../planning/09-Delivery-and-Decisions.md#m9-delivery-slices).
