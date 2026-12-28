# LlanPharm Verification and Traceability Plan

Requirements baseline 0.1 | 29 November 2026 | Coverage ledger updated 1 December 2026 | Document VTP

## Purpose and evidence status

This plan maps every SRS requirement to a BRS outcome design document and minimum acceptance test. It adds end to end failure scenarios that cross feature boundaries. The original scenarios are acceptance obligations. The current matrix records bounded local evidence and remaining milestone gates; it does not mark every scenario executed or every requirement accepted. Follow the [current delivery checklist](09-Delivery-and-Decisions.md#current-delivery-checklist) for work order. Documentation checks validate identifiers, links and coverage only.

Use unit tests for domain invariants integration tests for real provider database transactions and API authority browser tests for the PWA and manual or automated device tests for storage printing and recovery. Professional review validates enabled clinical and financial policy. Provider sandbox and production acceptance are separate evidence categories.

## Traceability matrix

Every SRS requirement has an acceptance ID, current evidence status and remaining milestone owner(s). **Partial** means a linked local slice covers part of the requirement; **Open** means complete product acceptance is unrecorded, including where inherited platform code already exists. No full requirement or release acceptance is asserted by these statuses. M1-M7 technical evidence is dated and must be revalidated when affected runtime code changes. Remaining M7-M19 gates are defined in [09](09-Delivery-and-Decisions.md#remaining-work-checklist); their numbers identify work packages, not delivery stages.

The first four columns preserve the original requirement/business/design/acceptance mapping. The last column identifies the remaining work packages, whose exit criteria explain what is still needed. Each parent milestone must expand its own SRS acceptance cases before implementation. This ledger allocates remaining scope; it is not a fresh audit of all inherited platform behavior.

| Requirement | Business | Design | Acceptance test | Current evidence / status | Remaining milestone gates |
| --- | --- | --- | --- | --- | --- |
| SRS-TEN-01 | BR 01 | 03-ISD | AT-TEN-01 | Partial - [M2](../development/branch-till-enrollment.md), [M3](../development/catalog-stock-foundation.md), [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): tenant-bound Operations and professional evidence/API denial | [M17](09-Delivery-and-Decisions.md#remaining-work-checklist), [M19](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-02 | BR 01 | 03-ISD | AT-TEN-02 | Partial - [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): branch-bound inventory/professional duties and action eligibility; full product branch roles open | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-03 | BR 01 | 03-ISD | AT-TEN-03 | Partial - [M3](../development/catalog-stock-foundation.md): branch ownership and stock fences; merchant/fiscal scope open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-04 | BR 15 | 03-ISD | AT-TEN-04 | Partial - [M2](../development/branch-till-enrollment.md): key-bound online enrollment; recovery epoch acceptance open | [M16](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-05 | BR 06 | 03-ISD | AT-TEN-05 | Partial - [M1](../development/offline-till-foundation.md), [M6](../development/offline-staff-and-consumption.md): independent local primitives/stock use; checkout/print open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-06 | BR 13 | 03-ISD | AT-TEN-06 | Partial - [M2](../development/branch-till-enrollment.md), [M4](../development/signed-stock-allocations.md), [M6](../development/offline-staff-and-consumption.md): revocation retains unknown holds; replacement workflow open | [M16](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-07 | BR 15 | 03-ISD | AT-TEN-07 | Open - full product acceptance unrecorded | [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-08 | BR 12 | 03-ISD | AT-TEN-08 | Partial - [M2](../development/branch-till-enrollment.md), [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): explicit administration versus professional permissions and own-evidence scope; pilot/finance roles open | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-TEN-09 | BR 15 | 09-Delivery-and-Decisions | AT-TEN-09 | Open - full product acceptance unrecorded | [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-01 | BR 02 | 04-Domain-and-Data | AT-CAT-01 | Partial - [M3](../development/catalog-stock-foundation.md): structured local formulation | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-02 | BR 02 | 04-Domain-and-Data | AT-CAT-02 | Partial - [M3](../development/catalog-stock-foundation.md) established product and pack identity. [M9.1](../development/reviewed-pack-lifecycle.md) verifies tenant-scoped barcode resolution, reviewed revision and retirement. Purchasing and checkout acceptance remain open. | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-03 | BR 02 | 04-Domain-and-Data | AT-CAT-03 | Partial - [M3](../development/catalog-stock-foundation.md) verifies exact compatible pack quantities. [M9.1](../development/reviewed-pack-lifecycle.md) verifies immutable version-specific conversion, stale draft rejection and preserved stock postings. Broader purchasing and supply conversion remain open. | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-04 | BR 03 | 04-Domain-and-Data | AT-CAT-04 | Partial - [M9.3](../development/catalog-product-lifecycle.md) verifies independent whole-container and full pack terms, incompatible ratios and exact signed inventory use. Opened-container handling and checkout acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-05 | BR 02 | 04-Domain-and-Data | AT-CAT-05 | Partial - [M3](../development/catalog-stock-foundation.md) established local review and provenance. [M9.3](../development/catalog-product-lifecycle.md) retains the source terms and independent review per product revision. Licensed master imports and source acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-06 | BR 02 | 04-Domain-and-Data | AT-CAT-06 | Partial - [M3](../development/catalog-stock-foundation.md): controlled local additions; global promotion acceptance open | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-07 | BR 02 | 04-Domain-and-Data | AT-CAT-07 | Partial - [M9.1](../development/reviewed-pack-lifecycle.md) preserves approved pack conversions. [M9.2](../development/batch-recall-and-fefo.md) verifies recalls. [M9.3](../development/catalog-product-lifecycle.md) verifies retained product versions, source corrections and retirement. Registration and tax lifecycle acceptance remain open. | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CAT-08 | BR 02 | 04-Domain-and-Data | AT-CAT-08 | Partial - [M9.3](../development/catalog-product-lifecycle.md) verifies non-medicine products with explicit approved undated lots through stock posting and till inventory use. Purchasing and checkout acceptance remain open. | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-01 | BR 03 | 04-Domain-and-Data | AT-CLI-01 | Partial - [M8.1](../development/clinical-intake.md): patient lookup/registration and confirmed merges preserve original intake links. OTC checkout and sale history acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-02 | BR 03 | 04-Domain-and-Data | AT-CLI-02 | Partial - [M8.1](../development/clinical-intake.md), [M8.2a](../development/prescription-evidence.md): intake metadata, encrypted attachment upload and durable quarantine state verified. Disconnected evidence sync remains open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-03 | BR 03 | 04-Domain-and-Data | AT-CLI-03 | Partial - [M8.3](../development/prescription-regimens.md) verified fixed interval, calendar, as-needed, taper and multi-segment recording. Complex schedules require manual quantity confirmation. Real pilot regimen scenarios remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-04 | BR 03 | 04-Domain-and-Data | AT-CLI-04 | Partial - [M8.3](../development/prescription-regimens.md) reports the interval or calendar count and dose, and blocks incompatible units and fractional automatic totals. Pilot product and professional review remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-05 | BR 03 | 04-Domain-and-Data | AT-CLI-05 | Partial - [M8.3](../development/prescription-regimens.md) requires a clarification reference for ambiguous shorthand, derives meal directions from explicit fields and retains independently reviewed labels. Signed-in and printed label acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-06 | BR 03 | 04-Domain-and-Data | AT-CLI-06 | Partial - [M7](../development/professional-branch-authority.md) verifies professional authority. [M8.3 regimen review](../development/prescription-regimens.md) and [M8.4a release](../development/prescription-release.md) retain the responsible actors, safety assessment and holds. Actual substitution approvals and checkout acceptance remain open. | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-07 | BR 03 | 04-Domain-and-Data | AT-CLI-07 | Partial - [M8.4a](../development/prescription-release.md) verifies the prescribed quantity, retained authorizations and a transactionally bounded remaining authorization balance under competing connected requests. Supply posting and offline grant consumption remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-08 | BR 03 | 04-Domain-and-Data | AT-CLI-08 | Partial - [M8.2b](../development/prescription-safety.md): explicit encounter allergy statuses and manual interaction source, scope and read-time freshness verified. Approved interaction source and clinical acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-09 | BR 17 | 04-Domain-and-Data | AT-CLI-09 | Partial - [M7](../development/professional-branch-authority.md) retains branch premises and policy approval. [M8.4a](../development/prescription-release.md) denies missing or restricted scope on the routine path. Item-specific identification, prescriber, register and restricted-supply acceptance remain open. | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-CLI-10 | BR 03 | 04-Domain-and-Data | AT-CLI-10 | Partial - [M8.2b](../development/prescription-safety.md): optional local ICD-10/11 lookup and retained source, release, author, documented certainty and evidence verified with synthetic entries. Approved live catalogue and clinical acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-01 | BR 04 | 04-Domain-and-Data | AT-PUR-01 | Open - full product acceptance unrecorded | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-02 | BR 04 | 04-Domain-and-Data | AT-PUR-02 | Open - full product acceptance unrecorded | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-03 | BR 04 | 04-Domain-and-Data | AT-PUR-03 | Open - full product acceptance unrecorded | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-04 | BR 10 | 04-Domain-and-Data | AT-PUR-04 | Open - full product acceptance unrecorded | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-05 | BR 10 | 04-Domain-and-Data | AT-PUR-05 | Open - full product acceptance unrecorded | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-06 | BR 04 | 04-Domain-and-Data | AT-PUR-06 | Partial - [M13.4](../development/accounting-payables.md) verifies supplier credit notes that reduce the payable and settle the linked invoice without altering it; supplier returns of stock (M12) remain open | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PUR-07 | BR 18 | 04-Domain-and-Data | AT-PUR-07 | Partial - [M3](../development/catalog-stock-foundation.md): reviewed physical opening quantities; [M13.1](../development/accounting-ledger-core.md): reviewed opening journal against opening balance equity; supplier and customer opening balances open | [M12](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist), [M19](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-01 | BR 05 | 05-Offline-and-Synchronization | AT-INV-01 | Partial - [M3](../development/catalog-stock-foundation.md), [M6](../development/offline-staff-and-consumption.md): physical movement/projection reconciliation | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-02 | BR 05 | 05-Offline-and-Synchronization | AT-INV-02 | Partial - [M3](../development/catalog-stock-foundation.md) enforces stock eligibility. [M9.2](../development/batch-recall-and-fefo.md) verifies immediate recall, signed notice retention on restart, and the historical journal cutoff. Pilot recall acknowledgement and freshness acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-03 | BR 05 | 05-Offline-and-Synchronization | AT-INV-03 | Partial - [M9.2](../development/batch-recall-and-fefo.md) verifies exact offline FEFO splits within the till's verified grants, including capacity reserved to another till. Actual checkout and approved exceptions remain open. | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-04 | BR 06 | 05-Offline-and-Synchronization | AT-INV-04 | Partial - [M4](../development/signed-stock-allocations.md), [M6](../development/offline-staff-and-consumption.md): finite reservation and technical quantity consumption; sale integration open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M16](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-05 | BR 06 | 05-Offline-and-Synchronization | AT-INV-05 | Partial - [M5](../development/unused-stock-budget-returns.md), [M6](../development/offline-staff-and-consumption.md): unused return and consumed final-watermark settlement; loss/restore open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M16](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-06 | BR 05 | 05-Offline-and-Synchronization | AT-INV-06 | Partial - [M3](../development/catalog-stock-foundation.md): same-owner transfer custody/partial receipt; [M9.4](../development/stocktake-transfer-and-reorder.md): partial dispatch, shortage and transit-loss review | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-07 | BR 05 | 05-Offline-and-Synchronization | AT-INV-07 | Partial - [M3](../development/catalog-stock-foundation.md): reviewed adjustments/stale positions; [M9.4](../development/stocktake-transfer-and-reorder.md): blind stocktake and independent variance review | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-08 | BR 05 | 05-Offline-and-Synchronization | AT-INV-08 | Partial - [M3](../development/catalog-stock-foundation.md): restriction/quarantine primitives; recall exposure/returns open | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-INV-09 | BR 11 | 05-Offline-and-Synchronization | AT-INV-09 | Partial - [M9.4](../development/stocktake-transfer-and-reorder.md): explained reorder proposals by location; procurement open | [M9](09-Delivery-and-Decisions.md#remaining-work-checklist), [M12](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-01 | BR 07 | 04-Domain-and-Data | AT-SAL-01 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-02 | BR 07 | 04-Domain-and-Data | AT-SAL-02 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-03 | BR 07 | 04-Domain-and-Data | AT-SAL-03 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-04 | BR 06 | 04-Domain-and-Data | AT-SAL-04 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M11](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-05 | BR 16 | 04-Domain-and-Data | AT-SAL-05 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-06 | BR 10 | 04-Domain-and-Data | AT-SAL-06 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SAL-07 | BR 05 | 04-Domain-and-Data | AT-SAL-07 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-01 | BR 08 | 06-Interface-and-Integration | AT-PAY-01 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-02 | BR 08 | 06-Interface-and-Integration | AT-PAY-02 | Open - full product acceptance unrecorded | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-03 | BR 08 | 06-Interface-and-Integration | AT-PAY-03 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-04 | BR 08 | 06-Interface-and-Integration | AT-PAY-04 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-05 | BR 08 | 06-Interface-and-Integration | AT-PAY-05 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-06 | BR 08 | 06-Interface-and-Integration | AT-PAY-06 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-07 | BR 08 | 06-Interface-and-Integration | AT-PAY-07 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-08 | BR 10 | 06-Interface-and-Integration | AT-PAY-08 | Partial - [M13.6](../development/accounting-receivables.md) verifies customer credit limits and a live credit check on posted balances; enforcement at checkout (M10) and offline credit authority (M11) remain open | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-09 | BR 08 | 06-Interface-and-Integration | AT-PAY-09 | Open - full product acceptance unrecorded | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-PAY-10 | BR 11 | 06-Interface-and-Integration | AT-PAY-10 | Partial - [M13.5](../development/accounting-cash-bank.md) verifies statement import, matching and bank reconciliation on the ledger side, and [M13.6](../development/accounting-receivables.md) a synthetic provider settlement with its fee stated apart; shift and real provider settlement (M11) remain open | [M11](09-Delivery-and-Decisions.md#remaining-work-checklist), [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-01 | BR 10 | 04-Domain-and-Data | AT-FIN-01 | Partial - [M13.1](../development/accounting-ledger-core.md): balanced journals, posting contract idempotent per source occurrence (exact replay returns the journal, changed content refused); [M13.6](../development/accounting-receivables.md) posts synthetic sales, returns, their cost and settlements once; real sales (M10) open | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-02 | BR 10 | 04-Domain-and-Data | AT-FIN-02 | Partial - [M13.2](../development/accounting-stock-valuation.md): moving weighted average per legal owner and product; transfers between branches carry issue value through stock in transit with no revenue; subledger reconciles to the inventory control accounts; [M13.6](../development/accounting-receivables.md) posts cost of sales at that average from synthetic sales; real sales (M10) open | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-03 | BR 10 | 04-Domain-and-Data | AT-FIN-03 | Partial - [M13.2](../development/accounting-stock-valuation.md): stock occurrences queue as Pending/Posted/Failed/Ignored with a sanitized reason, retry and Stock Postings exception screen; [M13.6](../development/accounting-receivables.md) adds the same for sales, returns and settlements; synchronized sales join with M10 | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-04 | BR 10 | 04-Domain-and-Data | AT-FIN-04 | Partial - [M13.1](../development/accounting-ledger-core.md): posting-role mappings, period close/reopen with reason, reversal links, late subledger postings keep their date and post into the next open period; [M13.7](../development/accounting-period-close.md): close checklist with audited override, year-end close to retained earnings and locked periods; real sales (M10) open | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-05 | BR 09 | 04-Domain-and-Data | AT-FIN-05 | Partial - [M13.3](../development/accounting-vat-etims.md) verifies dated tax codes, rates and product classification, refusal of unclassified products and posted snapshots that a later rate does not change; [M13.6](../development/accounting-receivables.md) taxes a return at its sale's date; sales invoices (M10) and tax-owner review remain open. | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-06 | BR 09 | 04-Domain-and-Data | AT-FIN-06 | Open - full product acceptance unrecorded | [M14](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-07 | BR 09 | 04-Domain-and-Data | AT-FIN-07 | Open - full product acceptance unrecorded | [M14](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-FIN-08 | BR 10 | 04-Domain-and-Data | AT-FIN-08 | Partial - [M13.1](../development/accounting-ledger-core.md): trial balance by legal owner or branch and account enquiry; [M13.6](../development/accounting-receivables.md) adds receivables and customer deposits control reports; [M13.7](../development/accounting-period-close.md) adds profit and loss and balance sheet by legal owner or branch, with pending postings, drafts and open periods stated on every report; till and device cutoffs (M10, M11) open | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-01 | BR 06 | 05-Offline-and-Synchronization | AT-SYN-01 | Partial - [M1](../development/offline-till-foundation.md), [M6](../development/offline-staff-and-consumption.md): durable primitive/quantity outbox; complete sales open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-02 | BR 06 | 05-Offline-and-Synchronization | AT-SYN-02 | Partial - [M6](../development/offline-staff-and-consumption.md): quantity replay/changed-content denial | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-03 | BR 06 | 05-Offline-and-Synchronization | AT-SYN-03 | Partial - [M6](../development/offline-staff-and-consumption.md): window quantity sequence/hash; sale/return dependencies open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-04 | BR 12 | 05-Offline-and-Synchronization | AT-SYN-04 | Open - full product acceptance unrecorded | [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-05 | BR 06 | 05-Offline-and-Synchronization | AT-SYN-05 | Partial - [M6](../development/offline-staff-and-consumption.md): foreground quantity synchronization/reconnect | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-06 | BR 13 | 05-Offline-and-Synchronization | AT-SYN-06 | Partial - [M1](../development/offline-till-foundation.md), [M6](../development/offline-staff-and-consumption.md): injected storage fault rollback; actual quota/disk open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-07 | BR 13 | 05-Offline-and-Synchronization | AT-SYN-07 | Open - full product acceptance unrecorded | [M15](09-Delivery-and-Decisions.md#remaining-work-checklist), [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-08 | BR 17 | 05-Offline-and-Synchronization | AT-SYN-08 | Partial - [M6](../development/offline-staff-and-consumption.md): divergence blocks work; responsible review workflow open | [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-09 | BR 13 | 05-Offline-and-Synchronization | AT-SYN-09 | Partial - [M4](../development/signed-stock-allocations.md), [M6](../development/offline-staff-and-consumption.md): ordinary clock/watermark fences; restored/lost-device recovery open | [M16](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SYN-10 | BR 11 | 05-Offline-and-Synchronization | AT-SYN-10 | Partial - [M6](../development/offline-staff-and-consumption.md): local/accepted quantity status; accounting/fiscal status open | [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-01 | BR 12 | 07-Security-and-Operations | AT-SEC-01 | Partial - [M2](../development/branch-till-enrollment.md), [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): MFA/live explicit permissions, same-token access removal and deactivation tested on professional APIs; full product acceptance open | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-02 | BR 12 | 07-Security-and-Operations | AT-SEC-02 | Partial - [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): inventory staff rights separated from current professional evidence; offline professional actions denied; approved pilot clinical/offline policy open | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-03 | BR 12 | 07-Security-and-Operations | AT-SEC-03 | Partial - [M8.1](../development/clinical-intake.md), [M8.2a](../development/prescription-evidence.md): MFA/permission and branch/draft scoping, clean-only download and integrity denial verified on disposable PostgreSQL. Live privacy and recovery acceptance remain open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-04 | BR 12 | 07-Security-and-Operations | AT-SEC-04 | Partial - [M2](../development/branch-till-enrollment.md), [M8.1](../development/clinical-intake.md), [M8.2b](../development/prescription-safety.md): connected care records distinguish Unknown from explicitly reported absence. Till enrollment keeps patient history off the device. Full privacy acceptance remains open. | [M8](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-05 | BR 12 | 07-Security-and-Operations | AT-SEC-05 | Partial - [M3](../development/catalog-stock-foundation.md), [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): retained actor-attributed stock and professional evidence/audit; full clinical/finance history open | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M14](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-06 | BR 12 | 07-Security-and-Operations | AT-SEC-06 | Partial - [M2](../development/branch-till-enrollment.md), [M4](../development/signed-stock-allocations.md), [M6](../development/offline-staff-and-consumption.md), [M7](../development/professional-branch-authority.md): proof and professional body logging exclusions; full product telemetry open | [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-07 | BR 11 | 07-Security-and-Operations | AT-SEC-07 | Open - full product acceptance unrecorded | [M13](09-Delivery-and-Decisions.md#remaining-work-checklist), [M15](09-Delivery-and-Decisions.md#remaining-work-checklist), [M17](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-SEC-08 | BR 13 | 07-Security-and-Operations | AT-SEC-08 | Open - full product acceptance unrecorded | [M16](09-Delivery-and-Decisions.md#remaining-work-checklist), [M19](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-01 | BR 16 | 08-Verification-and-Traceability | AT-NFR-01 | Open - full product acceptance unrecorded | [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-02 | BR 11 | 08-Verification-and-Traceability | AT-NFR-02 | Open - full product acceptance unrecorded | [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-03 | BR 06 | 08-Verification-and-Traceability | AT-NFR-03 | Partial - [M4](../development/signed-stock-allocations.md), [M6](../development/offline-staff-and-consumption.md): 12-hour maximum; defined outage workload not measured | [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-04 | BR 16 | 08-Verification-and-Traceability | AT-NFR-04 | Open - full product acceptance unrecorded | [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-05 | BR 13 | 08-Verification-and-Traceability | AT-NFR-05 | Open - full product acceptance unrecorded | [M16](09-Delivery-and-Decisions.md#remaining-work-checklist), [M19](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-06 | BR 13 | 08-Verification-and-Traceability | AT-NFR-06 | Open - full product acceptance unrecorded | [M18](09-Delivery-and-Decisions.md#remaining-work-checklist), [M19](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-07 | BR 14 | 08-Verification-and-Traceability | AT-NFR-07 | Partial - [M1](../development/offline-till-foundation.md), [M6](../development/offline-staff-and-consumption.md): .NET 10 and tested architecture boundaries; DEC 16 remains open | [M7](09-Delivery-and-Decisions.md#remaining-work-checklist), [M10](09-Delivery-and-Decisions.md#remaining-work-checklist), [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-08 | BR 05 | 08-Verification-and-Traceability | AT-NFR-08 | Partial - [M3](../development/catalog-stock-foundation.md), [M4](../development/signed-stock-allocations.md), [M6](../development/offline-staff-and-consumption.md): bounded quantity queries/concurrency; checkout/report profiling open | [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-09 | BR 13 | 08-Verification-and-Traceability | AT-NFR-09 | Open - full product acceptance unrecorded | [M15](09-Delivery-and-Decisions.md#remaining-work-checklist), [M18](09-Delivery-and-Decisions.md#remaining-work-checklist) |
| SRS-NFR-10 | BR 17 | 08-Verification-and-Traceability | AT-NFR-10 | Partial - [M1](../development/offline-till-foundation.md), [M2](../development/branch-till-enrollment.md), [M3](../development/catalog-stock-foundation.md), [M4](../development/signed-stock-allocations.md), [M5](../development/unused-stock-budget-returns.md), [M6](../development/offline-staff-and-consumption.md): local evidence/limits recorded; release sign-off open | [M19](09-Delivery-and-Decisions.md#remaining-work-checklist) |

Each acceptance test is defined beside its requirement in the SRS. The associated design is the primary owner; cross cutting controls also apply. A row establishes coverage intent rather than a passing result.

## End to end acceptance scenarios

### V 01 Tenant boundaries

Exercise: Create two chain tenants and two branches within chain A. Attempt cloud direct identifier file export cache sync and provider ownership access from unauthorized scopes.

Expected: All foreign tenant access is denied without leaking sensitive existence. Branch access follows explicit authority and platform support access remains separately controlled.

Requirements: SRS-TEN-01 SRS-TEN-02 SRS-SEC-03.

### V 02 Disconnected last stock

Exercise: Receive ten units in one eligible batch. Issue four units to each of two tills and retain two centrally. Disconnect both devices and attempt a fifth sale on each.

Expected: Each device can consume only its assigned four. Central online sales cannot consume the outstanding grants. Reconnect and reconcile eight supplies plus two remaining.

Requirements: SRS-INV-04 SRS-TEN-05.

### V 03 Surrender acknowledgement loss

Exercise: Freeze a grant after partial local consumption. Submit its final sequence and surrender. Drop the server acknowledgement and attempt selling and central reallocation.

Expected: Source remains frozen. Querying returns one durable closure and only then makes unused authority available. No client can revive the surrendered grant.

Requirements: SRS-INV-05.

### V 04 Local commit crash points

Exercise: Inject failure before commit during commit after commit before success and after success before print.

Expected: Every acknowledged sale has all local facts and outbox work. An unacknowledged but committed sale is discoverable and reprinted without a second sale.

Requirements: SRS-SAL-04 SRS-SAL-05 SRS-SYN-01.

### V 05 Duplicate replay

Exercise: Upload one completed sale repeatedly drop acknowledgements restart the client and resend the same operation. Then reuse its ID with changed content.

Expected: One set of stock, sales, and accounting effects exists. Identical retries return the original outcome. Changed content raises an integrity exception.

Requirements: SRS-SYN-02 SRS-FIN-01.

### V 06 Missing dependency

Exercise: Deliver a correction before its original sale and skip one device sequence. Upload records from another device with an earlier client timestamp.

Expected: Dependent work waits for its source. Device timestamps do not rewrite other device order. Missing work is visible and resumable.

Requirements: SRS-SYN-03.

### V 07 Competing browser sessions

Exercise: Open two tabs on one enrollment and attempt simultaneous checkout. Copy a stale local dataset and reconnect it after later consumption.

Expected: Normal multi tab use allows one writer. Reconnected stale state is fenced. Document the residual inability to detect privileged rollback while fully disconnected.

Requirements: SRS-TEN-04 SRS-SYN-09.

### V 08 Storage exhaustion and data loss

Exercise: Deny persistence permission exhaust quota interrupt an upgrade and separately delete the browser profile on a test device.

Expected: Unsafe new completion stops before success. Prior recoverable work remains intact where storage exists. Profile loss invokes the agreed disaster procedure without claiming cloud recovery of unsent sales.

Requirements: SRS-SYN-06 SRS-SYN-07 SRS-SEC-08.

### V 09 Prescription concurrency

Exercise: Allocate one prescription line's remaining supply to till A. Disconnect A and B and attempt to fulfill it at both including local transcription of the same paper source.

Expected: Only assigned electronic fulfillment rights can be consumed. A newly transcribed paper source follows the professionally reviewed duplicate detection limitation policy.

Requirements: SRS-CLI-07 SRS-CLI-02.

### V 10 Regimen and labels

Exercise: Enter fixed interval PRN taper ambiguous shorthand incompatible units and multi ingredient prescriptions then produce a long name label.

Expected: Unsupported calculations require review. No implied food instructions are added. Labels remain readable and professional approval is attributable.

Requirements: SRS-CLI-03 SRS-CLI-04 SRS-CLI-05.

### V 11 Stale recall and professional authority

Exercise: Recall a batch while one device is disconnected revoke a user's permission and attempt verification as an administrative owner without clinical grants.

Expected: Connected actions reflect the change. Offline behavior follows the reviewed freshness and expiry policy and discloses its limits. Ownership alone never grants clinical authority.

Requirements: SRS-INV-02 SRS-CLI-06 SRS-SEC-02.

### V 12 Procurement and free stock

Exercise: Order quantities receive a short delivery with free units quarantine one batch and match a later supplier invoice including freight and a supplier credit.

Expected: Accepted eligible quantity cost clearing and payable reconcile. Quarantined and rejected stock are not sellable and the invoice does not create duplicate inventory.

Requirements: SRS-PUR-03 SRS-PUR-04 SRS-PUR-05.

### V 13 Transfer discrepancy

Exercise: Partially issue an approved transfer receive fewer units with damaged goods and close only after an approved resolution.

Expected: Source transit destination and loss quantities conserve stock. No stage makes the same physical quantity sellable at both locations.

Requirements: SRS-INV-06.

### V 14 Live stocktake

Exercise: Start a blind count at a documented cutoff complete a sale and transfer during counting then submit an adjustment.

Expected: Count reconciliation accounts for intervening movements and only the genuine approved variance posts to stock and finance.

Requirements: SRS-INV-07.

### V 15 Mixed tender cash change

Exercise: Settle an invoice using two verified M-Pesa receipts card and cash with cash tendered greater than its required application.

Expected: Allocations equal the invoice settlement amount cash change is correct and each receipt retains its remaining balance and provider identity.

Requirements: SRS-PAY-01 SRS-PAY-02.

### V 16 Competing payment allocation

Exercise: Have two tills allocate the same provider receipt concurrently then retry notifications and use the same code under a different merchant environment.

Expected: The receipt balance is consumed once under the correct merchant scope and no cross tenant allocation occurs.

Requirements: SRS-PAY-04.

### V 17 Delayed electronic outcome

Exercise: Time out an STK collection cancel its cart deliver verified success twice then reverse the receipt in a separate test.

Expected: One unallocated receipt and a recovery task exist. No duplicate sale appears. A reversal preserves original evidence and initiates governed recovery.

Requirements: SRS-PAY-03 SRS-PAY-06.

### V 18 Offline payment limits

Exercise: Disconnect a till and enter an SMS code an unverified card reference and a credit sale with no credit allowance.

Expected: No unsupported evidence becomes verified money. A held bill or explicitly approved exposure remains distinct from a paid completed supply.

Requirements: SRS-PAY-05 SRS-PAY-07 SRS-PAY-08.

### V 19 Refund and disposition

Exercise: Refund part of a mixed tender invoice through a pending provider refund and accept returned medicine physically.

Expected: Refund status remains pending until confirmed. Returned stock enters the governed disposition state and prescription rights are not automatically replenished.

Requirements: SRS-PAY-09 SRS-INV-08.

### V 20 Fiscal uncertainty

Exercise: Submit an invoice simulate timeout after provider acceptance query status retry and issue a linked credit note.

Expected: One fiscal invoice is retained with its original identity and one approved correction path. Local operational and fiscal states remain distinct.

Requirements: SRS-FIN-06 SRS-FIN-07.

### V 21 Period and settlement reconciliation

Exercise: Upload a late offline sale after period close settle provider receipts net of fees and retry accounting delivery.

Expected: Approved late posting retains event date balanced journals occur once and clearing explains fees net deposits and pending money.

Requirements: SRS-FIN-01 SRS-FIN-04 SRS-PAY-10.

### V 22 Tenant and device disaster recovery

Exercise: Restore a cloud backup older than several consumed grants and provider receipts then recover a lost till from an encrypted export.

Expected: Writes remain fenced until reconciliation prevents reissued authority duplicate allocation or duplicate posting. Old enrollment cannot become a second active spender.

Requirements: SRS-SEC-08 SRS-SYN-09.

### V 23 Hardware and usability

Exercise: Use the actual Windows browser scanner receipt and label printer models with keyboard only long product names empty paper and repeated scans.

Expected: The support matrix records actual results. Printer failure offers a safe reprint and scanning errors do not silently change pack size.

Requirements: SRS-NFR-01 SRS-NFR-04 SRS-SAL-05.

### V 24 Old client and protocol migration

Exercise: Create pending sales on the previous supported client version update assets and local schema while offline then reconnect.

Expected: Pending identifiers and contents survive and upload under supported protocol rules. Incompatible clients receive a safe actionable restriction.

Requirements: SRS-SYN-07 SRS-NFR-09.

### V 25 Catalog governance and imports

Exercise: Import duplicate products different pack barcodes unverified brands changed registration and versioned ICD records.

Expected: Review and provenance remain explicit incompatible conversions are refused and historical product and diagnosis snapshots remain intact.

Requirements: SRS-CAT-02 SRS-CAT-03 SRS-CAT-05 SRS-CLI-10.

## Proposed test environments

Use a synthetic tenant pair and at least two branches with two independently disconnected tills. Include a cloud provider database matching the chosen clone and actual Windows browser profiles. Production credentials and real patient data are not needed for initial failure proofs.

The load fixture proposes 50000 catalog items 20 branches 100 tills and retry traffic. Record reference CPU memory disk browser network shaping storage state seed and test duration. Do not present fixtures as actual customer scale. Exercise time changes offline policy expiry interrupted import and backlogs beyond one working shift.

## Release acceptance evidence

| Evidence category | Required record |
| --- | --- |
| Business scope | Product owner and pilot lead review decisions and exclusions |
| Professional workflows | Named pharmacist review of prescribing supply labels substitutions restricted items and returns |
| Finance and tax | Accountant and tax owner review of costing journals fiscal mapping and corrections |
| Automated checks | Commit commands environment database provider test outputs and unresolved failures |
| Client and hardware | Windows browser scanner printer models offline and accessibility results |
| Provider integration | Simulated sandbox and live merchant or fiscal results recorded independently |
| Operational recovery | Timed cloud restore local device loss grant fencing and reconciliation evidence |
| Privacy and security | Tenant and branch denials evidence access support scope and retention review |
| Training and pilot | Staff rehearsal shift close stocktake exceptions support and rollback procedure |

Initial production requires critical stock money clinical privacy and recovery scenarios to pass and no unowned unresolved critical defects. Product owners cannot replace a required professional or provider validation by marking a generic software test green. Proposed service targets require measured evidence and approved cost implications.

## Documentation quality checks

Validate unique SRS and acceptance IDs all BR parents design files relative links decision references and at least one acceptance criterion per requirement. Verify that the generated Word pack contains every numbered source document. Review pages for clipping long URLs table wrapping page breaks and navigation. These checks validate this pack only.


## Stock foundation implementation evidence — 30 November 2026

[Milestone 3](../development/catalog-stock-foundation.md) records tested boundaries for SRS-TEN-03, CAT-01/02/03/05/06, INV-01/02/06 and the delivered parts of INV-07/PUR-07. The record distinguishes physical custody/source costs from clinical supply and financial valuation, and lists the remaining portions of those requirements. Eleven current stock API/PostgreSQL/component cases passed, including concurrent quantity effects, stale counts, cross-tenant/owner fences, receipt replay after client state loss and retired-catalog history. These local tests do not represent complete requirement approval or pilot acceptance.

## Signed allocation implementation evidence — 30 November 2026

[Milestone 4](../development/signed-stock-allocations.md) verifies the central reservation/delivery portion of SRS-INV-04, retained-quantity safeguards relevant to INV-05, the confirmed 12-hour duration portion of NFR-03 and limited current-device/clock checks relevant to SYN-09. The current 30-case PostgreSQL/API/migration/browser suite and 19 Edge module/storage cases pass, alongside 316 unit and 71 architecture tests. Actual published-PWA acceptance includes downloading .NET-signed budgets and reopening the browser offline. Completed-sale consumption, surrender, privileged rollback/cloud restore protection, the proposed 10000-operation outage workload and professional approval are not claimed complete.

## Unused budget return evidence — 30 November 2026

[Milestone 5](../development/unused-stock-budget-returns.md) verifies the never-consumable budget portion of SRS-INV-05. Nine new PostgreSQL/API cases cover replay and changed-content denial, no physical movement, another till's retained reservations, MFA/permission/current-device/tenant denial, incomplete and raced issuance manifests, competing returns, stale proofs and expired/revoked budget holds, future consumable-purpose rejection, ledger mismatch and same-window database constraints. A real published-PWA case freezes before handoff, loses the manager response after commit, restarts offline frozen, retrieves the retained signed receipt and restarts offline returned. Six additional module cases verify device proof interoperability, storage failure and prototype writer fencing.

All 323 unit, 72 architecture, 40 scoped PostgreSQL/API/migration/browser and 25 Edge module/storage checks passed without skips. This provides bounded V 03 acknowledgement-loss evidence for unused budgets and V 05 replay evidence; partial consumption, final sequences, real checkout, lost-device recovery and privileged rollback remain unimplemented acceptance scenarios. Automated synthetic MFA headers do not replace human sign-in/MFA browser acceptance.

## Offline staff and consumption implementation evidence — 1 December 2026

[Milestone 6](../development/offline-staff-and-consumption.md) covers technical inventory portions of SRS-INV-04/05, SEC-02, SYN-01/02/03/05/06/10 and business-actor attribution relevant to SEC-05. Its window sequence is not a completed sales/returns dependency resolver. Signed watermark divergence blocks further work on reconnect, but SYN-09 device-loss/cloud-restore recovery remains open. No clinical, financial or full requirement sign-off is implied.

The new scenarios exercise human/self/branch/device/tenant authority, late historical uploads, assignment revocation, invalid-batch atomicity, same-reference/new-ID denial, competing uploads, same-pair aggregation, final-manifest/watermark checks and cross-till reservations. Published-PWA scenarios exercise encrypted key storage, wrong-passphrase denial, offline use/restart, storage-write failure, concurrent writers, expiry, acknowledgement loss and signed settlement recovery. They use synthetic accounts and authenticated test headers; real human sign-in/MFA remains separate. Final counts and render checks are recorded in the linked milestone evidence.
