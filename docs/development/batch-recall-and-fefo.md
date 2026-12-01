# Batch recall and till stock selection

M9.2 adds an explicit batch recall to **Catalog & Stock**, and first-expiry, first-out (FEFO) picking to **Inventory Use** on the till. Rehearse with synthetic stock, a verified legal owner and two registered tills.

## Record a recall

1. In **Batches**, open **Record Recall** for the exact catalog SKU, legal owner and lot. An authenticated stock approver with current MFA records a notice reference, reason and confirmation. The submitted recall takes effect immediately at the server's UTC millisecond cutoff.
2. Check that the expiry and physical quantity remain visible with the recall. New available-stock postings and new allocations use the existing eligibility check. A routine block can be lifted through the established controls. A recall remains a separate retained fact.
3. Reconnect the till. The signed journal inspection reports the recall cutoff for its own grants. The client retains that notice and blocks new use of the recalled batch after disconnecting or reloading. Foreground polling checks current status even when the till has nothing to upload. The signed state is scoped to the tenant, branch, installation and shift.

The server checks the recall cutoff while accepting signed inventory entries under the tenant lock. Authenticated entries whose recorded occurrence precedes the cutoff remain eligible for the existing reconciliation when the other checks pass. Entries at or after the cutoff need review. A rejected batch makes no partial stock changes. Preserve the pending signed evidence and follow the approved recovery process. Recall leaves the unused allocation held until ordinary verified settlement or return.

## Pick stock on the till

1. Refresh the signed rights and download all pages for the current shift. Choose a product and quantity in base units. The preview selects usable grants by earliest batch expiry and stable grant ID. It can split a pick across up to 20 grants on this till.
2. Pick the shown lots and enter the use reference. Commit rechecks the exact preview against verified local grants and makes the balance, entry and outbox changes atomically. If a concurrent action or a newer signed restriction changes the pick, refresh and compare the lot selection again.
3. An unallocated batch or another till's grant contributes zero availability. A known restriction, recall, revocation, expiry or depleted grant excludes it from selection.

The inventory journal signs the existing exact grant IDs and quantities. FEFO is enforced in the connected and disconnected Inventory Use screen against its locally verified manifest. Clinical, cash checkout and professionally approved FEFO exceptions remain in their respective work packages.

## Persistence and acceptance boundaries

The [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201190916_BatchRecall.cs) adds the optional recall cutoff, reference and a relational check that recalled stock stays blocked. The retained inventory event stores the command and actor. A downgrade would discard the recall cutoff used during journal ingestion and needs reconciliation before older software ingests pending work.

A disconnected till can apply recall information it has already received. New notices require contact. The twelve-hour shift cap is separate from any future pilot-approved recall freshness interval. DEC 05, actual recall notification and acknowledgement procedures, exposure tracing and recovery acceptance remain with M15 and the pilot policy review.

## Local verification

The .NET Release build and local till publish passed. Verification covered 345 unit tests, 72 architecture tests, 69 scoped PostgreSQL and API tests and 4 published till browser scenarios. The new browser case used two lots assigned to the test till and additional capacity reserved by a second till. It confirmed the exact FEFO split and the persisted recall after an offline restart. The API case verified the recall cutoff, atomic rejection of an overlapping upload, and stock and reservation totals before and after settlement. [Recall API test](../../tests/LP.Tests.Integration/Features/Operations/StockFoundationTests.Recall.cs) · [Till browser test](../../tests/LP.Tests.Browser/inventory-journal-acceptance.mjs).

Live recall drills, approved freshness rules and the connected stock approver's signed-in pilot acceptance remain open. [M9 delivery checklist](../planning/09-Delivery-and-Decisions.md#m9-delivery-slices).
