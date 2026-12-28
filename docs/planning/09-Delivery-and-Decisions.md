# LlanPharm Delivery Plan and Decision Register

Requirements baseline 0.1 | 29 November 2026 | Living delivery checklist updated 1 December 2026 | Document DDP

## Delivery intent

This is the current product delivery checklist. Start here to follow implementation order, status, remaining work and acceptance gates. The BRS/SRS define scope; the ISD and supporting designs define boundaries; [08 Verification and Traceability](08-Verification-and-Traceability.md#traceability-matrix) connects every SRS ID to current evidence and remaining milestones. Development records explain each delivered slice. The root PLAN files summarize this checklist and retain inherited template history.

The original documentation/clone preparation is historical: the owner renamed the checkout at E:\Projects\LlanPharm and selected PostgreSQL. See the [clone record](../development/llanpharm-clone-record.md). The current application baseline is .NET 10. No dates, staffing, costs, professional approvals or provider certifications are inferred from the technical implementation.

## Current delivery checklist

**Current position:** M1-M6 are implemented and locally verified within their recorded boundaries. **M7.1 engineering locally verified; M7.2 actual Kenya pilot professional review open.** **M8.1 through M8.4a and M9.1 through M9.3 are locally verified.** M9.4 stocktake, transfer discrepancies and reorder proposals is locally verified. M10.1 approved prices is next; its [plan](../development/pricing-plan.md) is approved. **M13.1 accounting ledger core is built** (moved ahead of M10-M12 on 2026-12-13, see the M13 slices below). M8.4b fulfillment and settlement remains open with M10 checkout integration. The full pharmacy release is incomplete. Hardware, deployed operation, clinical and financial acceptance, and recovery have open gates.

Implementation milestone numbers (M1, M2, ...) identify bounded work packages. Delivery Stage numbers (0-6 below) describe broader business outcomes. M6 is technical inventory reconciliation within Stages 2/3; it does not mean the Stage 6 pilot is complete. A checked milestone means its stated slice passed local verification, not that every associated SRS requirement or production release is accepted.

| Status | Meaning |
| --- | --- |
| Locally verified | Recorded implementation boundary and local evidence exist; other requirement/release gates can remain open |
| Next - definition/review | The next work package is identified; its policy and acceptance checklist must be made concrete before dependent runtime behavior is enabled |
| Planned | Remaining scope with no completion claim; refine into smaller slices before implementation |
| Partial | Some relevant evidence exists; the complete SRS acceptance criterion is still open |
| Open | No full requirement acceptance is claimed in this product ledger; inherited platform functionality may exist and must be assessed |

### Completed implementation milestones

| Done | Milestone and stage | Delivered boundary / SRS references | Evidence and remaining boundary |
| --- | --- | --- | --- |
| [x] | M1 Offline till foundation - Stage 2 | Standalone PWA, local transaction/restart/storage primitives; foundations for SRS-TEN-05, SRS-SYN-01/02/06 and SRS-NFR-07 | [M1 record](../development/offline-till-foundation.md). Prototype cash/grant tests do not authorize production checkout, printing or device-loss recovery. |
| [x] | M2 Branch and till enrollment - Stages 2/3 | Approved key-bound enrollment, revocation and tenant-bound local scope; foundations for SRS-TEN-01/04/06/08 | [M2 record](../development/branch-till-enrollment.md). Chain administration is implemented; complete branch/professional role scope and retirement/replacement recovery remain open. |
| [x] | M3 Legal ownership, catalog and stock - Stage 3 | Local catalog/packs, reviewed opening quantities, ledger, restrictions, counts and same-owner transfer custody; parts of SRS-TEN-03, SRS-CAT-01/02/03/05/06, SRS-PUR-07 and SRS-INV-01/02/06/07 | [M3 record](../development/catalog-stock-foundation.md). Procurement, full catalog lifecycle, stocktake orchestration and financial valuation remain open. |
| [x] | M4 Signed stock allocations - Stages 2/3 | Finite reservations, device-proof delivery and verified caching within fixed 12-hour windows; parts of SRS-INV-04/05, SRS-SYN-09 and SRS-NFR-03 | [M4 record](../development/signed-stock-allocations.md). Original budget-only rights remain unspendable. Confirmed duration is not measured outage capacity. |
| [x] | M5 Unused-budget returns - Stages 2/3 | Durable freeze, manager completion, full manifest, retained receipt and unused reservation release; bounded SRS-INV-05 evidence | [M5 record](../development/unused-stock-budget-returns.md). Limited to never-consumable budgets; expiry/revocation alone releases nothing. |
| [x] | M6 Staff authorization and consumption reconciliation - Stages 2/3 | Branch-assigned personal keys, local reauthentication, signed quantity journal, idempotent stock ingestion and final-watermark settlement; parts of SRS-INV-04/05, SRS-SEC-02/05 and SRS-SYN-01/02/03/05/06/09/10 | [M6 record](../development/offline-staff-and-consumption.md). Inventory quantities are implemented; pharmacist authority, prescriptions, invoices, payments and lost-device/cloud-restore recovery remain open. |

The prior M6 verification baseline is commit `110da20`: Release build/publish, 330 unit, 72 architecture, 52 distinct scoped integration/component/PWA and 25 browser regressions, plus desktop/narrow layout evidence. The [M6 record](../development/offline-staff-and-consumption.md#verification-checkpoint) preserves the 51-case successful full-run portion and corrected component assertion rerun. These historical results do not automatically verify later changes. Application database updates, deployment and remote CI were not part of M1-M6 delivery.

### Remaining work checklist

This is the proposed sequence of remaining work, with stable IDs for follow-through. M7.1 is locally verified; M7.2 needs actual pilot professional input. M8.1 patient identity and intake, M8.2a private prescription attachments, M8.2b safety history and diagnosis provenance, M8.3 regimens and labels, and M8.4a connected release decisions are locally verified using synthetic records. M9.1 reviewed pack conversions and retirement is locally verified. M9.2 recalled batch restrictions and till FEFO are locally verified. M9.3 product review, explicit expiry and sealed-container quantities are locally verified. M9.4 stocktake, transfer discrepancies and reorder proposals are locally verified. M10-M12 and M14-M19 remain planned. Dependencies can require an earlier policy/design decision even when its full implementation is listed later. Independent work, such as supplier administration or hardware evaluation, can proceed while professional decisions are reviewed; record any reordered slice here before starting it. Split large rows into child slices such as M9.1 without renumbering completed milestones. No Must requirement is deferred by this table.

| Done / status | Milestone and stage | Planned outputs / requirement scope | Minimum exit evidence and dependencies |
| --- | --- | --- | --- |
| [ ] Technical verified; pilot review open | M7 Professional policy and branch authority - Stages 2/4 | Versioned pilot professional policy, role/action matrix, branch assignment scope, named professional release authority distinct from stock.consume; SRS-TEN-02/08, SRS-CLI-06/09, SRS-SEC-01/02/05 | [M7.1 technical evidence](../development/professional-branch-authority.md) is verified (337 unit, 72 architecture, 70 scoped integration, 16 layout checks); complete M7.2 and the checklist below. Resolve the relevant DEC 05/08/10 policy inputs; no pharmacist permission may arise merely from an administrator/cashier role. |
| [ ] M8.1 through M8.4a verified locally | M8 Patient, prescription and professional supply - Stage 4 | OTC/patient identity, duplicate merge history, private prescription evidence, structured regimens/quantity explanation, reviewed labels, substitution/safety provenance, optional diagnosis coding and bounded partial-fulfillment rights; SRS-CLI-01 through SRS-CLI-10, SRS-SEC-03/04 | Pharmacist-reviewed scenarios; missing/unknown safety information is explicit; ambiguous quantities block release; concurrent disconnected tills cannot oversupply one prescription balance. Use M7.1 and the [Kenya rehearsal profile](../development/professional-branch-authority.md#kenya-pilot-rehearsal-profile) for synthetic engineering and verification. Live clinical acceptance requires M7.2, licensed/source decisions DEC 08 and approved privacy/evidence policy. Physical/sale effects integrate with M10. |
| [ ] M9.1 through M9.4 verified locally | M9 Catalog and physical inventory completion - Stage 3 | Catalog lifecycle, container/non-medicine policies, effective restrictions/recall data, FEFO and reviewed exceptions, full stocktake cutoff/variance workflow, transfer discrepancies and reorder proposals; SRS-CAT-01 through SRS-CAT-08, SRS-INV-01/02/03/06/07/08/09 | Versioned historical descriptions and conversions survive change; blocked stock is excluded; actual FEFO stays within own till rights; counts reconcile concurrent movements; unresolved custody stays visible. Existing M3/M4/M6 evidence is reused only for its tested boundary. Decide non-expiring item policy; recall exposure joins M8/M10/M14/M15. |
| [ ] Planned | M10 Pricing, checkout and sale acceptance - Stages 4/5 | Versioned price/tax snapshots, named price approvals, draft cart holds, cash tender/change scenario, operational receipt/reprint identity, atomic sale/supply/allowance/payment/audit/outbox and idempotent cloud acceptance; SRS-SAL-01 through SRS-SAL-07, SRS-PAY-02, SRS-TEN-03/05, SRS-INV-03/04/05, SRS-SYN-01/02/03/05/06/10 | A real permitted cash checkout survives offline restart and lost acknowledgement with one stock/supply/payment effect; failure acknowledges nothing partial. Depends on M7/M8/M9 for enabled items, approved price/tax/rounding definitions and the coordinated transaction decision DEC 12. Resolve needed DEC 06/14 contracts before posting; M11/M12/M13/M14 are required for the complete commercial workflow. The M1 cash primitive is not this deliverable. |
| [ ] Planned | M11 Split tenders and payment reconciliation - Stages 4/5 | Arbitrary/repeated tender allocations, M-Pesa STK/C2B lifecycle, external card references, approved credit, offline exposure rules, late success/reversal, refund states and shift/provider settlement; SRS-PAY-01 through SRS-PAY-10 | Duplicate/concurrent callbacks allocate verified funds once; acknowledgement/SMS evidence never masquerades as verified money; late funds remain recoverable; cash/change/fees reconcile independently. Depends on M10 and agreed merchant/provider/credit rules. Separate synthetic, sandbox and live-provider gates; linked return/refund execution completes with M14. |
| [ ] Planned | M12 Supplier procurement and opening migration completion - Stage 3 | Supplier governance, requests/orders/direct exceptions, actual receipt/quarantine/shorts, paid/free goods and costs, receipt/invoice matching, supplier corrections and remaining opening data; SRS-PUR-01 through SRS-PUR-07 | Orders do not change stock; actual accepted receipts do; invoice matching does not duplicate quantities; supplier returns/credits retain originals. Depends on M9 and approved DEC 06/14 cost/finance contracts; payable/valuation effects must reconcile with M13 before acceptance. |
| [ ] M13.1-M13.8 built | M13 Accounting, valuation and periods - Stage 5 | Balanced idempotent postings, reviewed valuation pool/method, payable/debtor/cash controls, pending/failed/posting queues, account mappings, periods/late arrivals and agreed reporting depth; SRS-FIN-01/02/03/04/08, SRS-PAY-10, SRS-PUR-04/05/06/07 | Operational source replay posts once; debits equal credits; control accounts and source totals reconcile; closed-period late arrival follows reviewed policy. Approve DEC 06/12/14 before dependent contracts are enabled; integrate M10/M11/M12. FIN-08 remains Should with explicit scope/scheduling review, not silent removal. |
| [ ] Planned | M14 Tax, fiscal documents and commercial corrections - Stages 4/5 | Effective tax/rounding, fiscal submit/query/uncertain/rejected/corrected states, linked sale voids/returns/credits/refunds and governed physical disposition; SRS-FIN-05/06/07, SRS-SAL-06, SRS-PAY-09, SRS-INV-08, SRS-PUR-06 | Original sale/provider/fiscal facts survive correction; uncertain fiscal outcomes are reconciled before retry issuance; refund and stock disposition are separate; returned medicines are not automatically sellable. Depends on M8/M10/M11/M12/M13 and pharmacist/accountant/tax-owner decisions DEC 07/10/14. Record merchant-specific sandbox and live acceptance separately. |
| [ ] Planned | M15 Full synchronization, compatibility and exception review - Stage 5 | Scoped resumable snapshots/deltas/tombstones, complete sale/return dependencies, durable domain outcomes, responsible conflict queues, current/previous-client contract and safe PWA/local-schema upgrades; SRS-SYN-01 through SRS-SYN-08, SRS-SYN-10, SRS-SEC-07, SRS-NFR-09 | Interrupted snapshots activate no partial dataset; older supported clients retain/upload pending business work; rejected physical facts remain attributable and actionable. Depends on M8-M14 business contracts; decide compatibility window under DEC 15. M6 inventory reconciliation remains bounded prior evidence. |
| [ ] Planned | M16 Device and cloud recovery - Stages 2/5/6 | Suspension/retirement/replacement with unknown consumption, approved encrypted recovery/export process, restore fencing, independent watermarks/receipts and reconciled cutover; SRS-TEN-04/06, SRS-INV-04/05, SRS-SYN-09, SRS-SEC-08, SRS-NFR-05 | Restore an older cloud and local dataset; prevent a second spender and duplicate stock/money/posting; reconcile independently retained evidence; measure actual loss/recovery time. Decide DEC 11 and unsent-data residual risk; original signing keys and supported-version contracts are prerequisites. Ordinary clock checks and a browser persistence grant do not close this gate. |
| [ ] Planned | M17 SaaS commercial and product security completion - Stages 1/5/6 | Assess inherited platform against pharmacy tenant/branch roles, module/capacity and offline entitlements, paid activation consent, live permission revocation, evidence minimization/retention and safe support/telemetry; SRS-TEN-01/02/07/08/09, SRS-SEC-01 through SRS-SEC-07 | Real signed-in roles and two-tenant/branch negative cases pass across API/files/jobs/sync; commercial changes require authorized recorded acceptance and preserve unfinished obligations/history. Resolve DEC 13 and applicable privacy/retention policy. Assess and keep proven StarterTemplate behavior; do not equate inherited functionality with pharmacy acceptance. |
| [ ] Planned | M18 Windows hardware, performance and operational certification - Stages 2/6 | Supported Windows browser/device/scanner/receipt/label matrix, keyboard/screen-reader checkout, actual quota/disk behavior, backlog/load/contention measurements, version support and observability; SRS-TEN-05, SRS-SAL-05, SRS-NFR-01/02/03/04/06/07/08/09/10 | Actual devices and reproducible datasets meet agreed targets; 12-hour outage backlog, printing/reprint and recovery are measured; no new N+1/lock-order regression. Resolve DEC 02/09/15/16 and the availability measurement policy. Hardware evaluation starts early; final certification uses M8-M17 workflows. Proposed numeric targets and the Should availability target remain subject to explicit review. |
| [ ] Planned | M19 Chain pilot and release acceptance - Stage 6 | Agreed pilot branches/tills, training, stock/finance opening approvals, real sign-in, provider and operational sign-offs, monitored rollout, incident ownership, backup/restore rehearsal and rollback/cutover pack; SRS-SEC-08, SRS-NFR-05/10 and all Must requirement exit gates | Reconcile all open rows in 08; named business, pharmacist, accountant, tax and operations reviewers accept actual evidence. M7-M18 required release outcomes are complete or an explicit scoped release change is recorded. Passing builds or a locally verified milestone never substitutes for hardware/provider/deployed/pilot acceptance. |

Mobile/customer ordering, advanced insurance/SHA/HMIS and LlanHealth remain Later scope. This sequence does not move an initial-release Must requirement into Later scope or approve clinical, tax, retention, credit or recovery policy values.

### M7 child slices

| Status | Child slice | Exit / remaining input |
| --- | --- | --- |
| [x] Locally verified | M7.1 Technical professional evidence and branch eligibility | [Implementation and verification record](../development/professional-branch-authority.md): retained evidence, independent policy approval, explicit live permissions, native UI and disposable PostgreSQL acceptance. |
| Open - professional input needed | M7.2 Actual Kenya pilot policy review | Named qualified pilot reviewer and actual PPB premises category, private reviewed evidence, approved action/clinical restrictions and recorded acceptance. No synthetic sign-off. |

### Next milestone M7 acceptance checklist

Status: **M7.1 engineering locally verified; M7.2 actual pilot professional review open**. Kenya is confirmed. Follow [the implementation and evidence record](../development/professional-branch-authority.md). No real professional policy approval is implied.

- [x] Record Kenya as the actual pilot/target market (owner, 1 December 2026, CONF 12).
- [x] Implement explicit role/action separation, branch professional duties, current reviewed credential/premises evidence, independent named policy approval and retained version/revocation/correction history.
- [x] Deny offline professional requests; keep M6's 12-hour inventory authority separate. Do not infer clinical eligibility from administrator/cashier labels, payment or stock.consume.
- [x] Implement the context-owned technical boundary, native manager/self-review Blazor page, live API permissions/MFA, same-account reviewer attribution and own-evidence queries.
- [x] Verify branch/tenant denial, expiry/revocation, latest-effective evidence with no stale fallback, exact replay, competing approvals and historical evidence preservation on disposable PostgreSQL.
- [x] Verify real password/TOTP/JWT API access removal and deactivation. Verify actual component output and desktop/narrow layouts separately. Record builds, 337 unit, 72 architecture and 70 scoped integration cases in the development record; normal local commit hooks apply.
- [ ] Name the actual qualified pilot professional/policy owner and record private reviewed evidence and actual PPB premises category.
- [ ] Obtain that professional's action/scope, restricted-medicine, substitution, release and emergency policy review; resolve relevant DEC 05/08/10 inputs. Confirm applicable source amendments and any future clinical offline freshness/reauthentication rules.
- [ ] Record actual human portal workflow acceptance and pilot professional sign-off. Keep M8 prescription/quantity/label/patient rules and every unperformed acceptance gate open.

The [rehearsal profile](../development/professional-branch-authority.md#kenya-pilot-rehearsal-profile) gives M8 a fictional reviewer and branch for development and QA. M7.2 closes with the live pilot’s actual branch classification, qualified reviewer and signed policy. Policy-dependent live clinical workflows require that review.

### M8 delivery slices

| Status | Slice | Exit evidence |
| --- | --- | --- |
| [x] Locally verified | M8.1 Patient identity and intake drafts | [Workflow and evidence](../development/clinical-intake.md). Current patient lookup and registration, confirmed duplicate merging, retained history, and branch-specific prescription source/prescriber/dates. Rehearse in a synthetic tenant. |
| [x] Locally verified | M8.2a Private prescription evidence | [Workflow and evidence](../development/prescription-evidence.md). Durable quarantine, recoverable scan leases, encrypted storage and clean-only scoped downloads verified. Live scanner, key recovery and disconnected evidence sync remain open. |
| [x] Locally verified | M8.2b Patient safety data and diagnosis provenance | [Workflow and evidence](../development/prescription-safety.md). Scoped allergy history, manual interaction scope and freshness, and local reviewed ICD selection with synthetic entries. DEC 08, actual pilot professional acceptance and cross-encounter reconciliation remain open. |
| [x] Locally verified | M8.3 Regimens, quantities and labels | [Workflow and evidence](../development/prescription-regimens.md). Structured schedules, explainable quantities, independent live review and retained label revisions. Pilot clinical review and print acceptance remain open. |
| [ ] M8.4a verified locally | M8.4 Professional decisions and fulfillment | M8.4a records connected professional decisions and bounded authorization. M8.4b coordinates actual handover and quantity settlement with M10. |
| [x] Locally verified | M8.4a Connected decisions and quantity authorization | [Workflow and evidence](../development/prescription-release.md). Live branch authority, exact evidence, product policy, competing partial authorizations and retained holds passed on disposable PostgreSQL. Actual pilot acceptance remains open. |
| Planned | M8.4b Fulfillment and settlement | Link handover, label and batch evidence to checkout and stock posting in M10. Verify single consumption of coordinated fulfillment rights and approved recovery, partial supply and return handling. Device-bound and restricted flows need DEC 05 and DEC 10 policy review. |

### M13 delivery slices

Reordered on 2026-12-13 with the owner's approval of the [accounting plan](../development/accounting-plan.md): the accounting core starts before M10/M11/M12 so later modules post through its contract. M12 carries supplier invoices for stock (goods receipt, GRNI, matching); before M12, Accounting takes supplier invoices for expenses only. Customer invoices are issued by M10 sales, not by Accounting. Live eTIMS submission moves from M14 to follow M10 directly. Payroll and HR stay out of scope.

| Status | Slice | Boundary and evidence |
| --- | --- | --- |
| [x] Built | M13.1 Ledger core | [Workflow and evidence](../development/accounting-ledger-core.md). Books per legal owner, pharmacy chart and posting roles, periods 1-12 plus 13, maker-checker manual and opening journals with reversal, idempotent posting contract with the late-arrival policy, trial balance and account enquiry, demo books. Browser check against the local stack and accountant review remain open. |
| [x] Built | M13.2 Stock valuation and postings | [Workflow and evidence](../development/accounting-stock-valuation.md). Operations stock feed, idempotent posting queue with Stock Postings exceptions and entered unit costs (SRS-FIN-03), moving weighted average per legal owner and product with a stock-in-transit account and owner-level reconciliation (SRS-FIN-02), required adjustment reason codes, maker-checker NRV write-downs, demo stock. Cost of sales waits for M10; browser check and accountant review remain open. |
| [x] Built | M13.3 Tax codes and eTIMS data design | [Workflow and evidence](../development/accounting-vat-etims.md). Tax codes per book with dated rates and rounding and a Kenya template whose KRA tax types stay unconfirmed until the tax owner confirms them; explicit dated product classification per book (an unclassified product cannot be taxed, AT-FIN-05); tax snapshots on posted lines checked by the posting contract; VAT summary per period reconciled to the control accounts; maker-checker VAT settlement and VAT adjustments; eTIMS item and tax-type fields stored, fiscal references designed for M10 and Phase 4. Live submission after M10. Tax-owner review and the browser check remain open. |
| [x] Built | M13.4 Payables | [Workflow and evidence](../development/accounting-payables.md). Supplier accounts; maker-checker expense invoices and credit notes with tax snapshots and the supplier eTIMS invoice number; supplier payments with allocations, partial payments and advances; aged payables, supplier statement and reconciliation to the trade payables control account. Stock invoices, GRNI and matching follow with M12. |
| [x] Built | M13.5 Cash and bank | [Workflow and evidence](../development/accounting-cash-bank.md). Registered bank, M-Pesa and branch cash accounts; maker-checker receipts, payments and transfers; CSV statement import with balance, continuity and repeat checks; suggested and manual matching; bank reconciliation report. Live bank feeds are out of scope; till and provider settlement follow with M10 and M11. |
| [x] Built | M13.6 Receivables, sales and settlement contracts | [Workflow and evidence](../development/accounting-receivables.md). Customer and scheme accounts with credit limits; maker-checker receipts, deposits and refunds with allocations; aged receivables, statements and reconciliation to the control accounts; in-process contracts that post sales, returns, their stock cost and provider settlements once, with a retained retry queue. Verified with synthetic occurrences; M10 and M11 send the real ones. |
| [x] Built | M13.7 Period close and financial statements | [Workflow and evidence](../development/accounting-period-close.md). Close checklist with an audited override; reopening with a kept history; year-end close to retained earnings by branch that locks the year; profit and loss and balance sheet by legal owner or branch; completeness stated on every report; CSV export. |
| [x] Built | M13.8 Fixed assets (light) | [Workflow and evidence](../development/accounting-fixed-assets.md). Asset categories and a register with maker-checker approval; straight-line depreciation posted once a month has ended; sale with VAT, write-off and correction; agreement of the register with the ledger and two close checks. |

### M9 delivery slices

| Status | Slice | Boundary and evidence |
| --- | --- | --- |
| [x] Locally verified | M9.1 Reviewed pack conversions and retirement | [Workflow and evidence](../development/reviewed-pack-lifecycle.md). Current barcode lookup, immutable conversion snapshots, independent review and stale draft protection verified on disposable PostgreSQL. SRS-CAT-02, SRS-CAT-03 and SRS-CAT-07 remain partial. |
| [x] Locally verified | M9.2 Batch restrictions, recall and FEFO | [Workflow and evidence](../development/batch-recall-and-fefo.md). Immediate recall, signed till notice, held reservations, historical upload cutoff and offline FEFO pick verified on synthetic data. Pilot acknowledgement, exposure tracing and freshness acceptance remain with M15. |
| [x] Locally verified | M9.3 Product lifecycle and container policies | [Workflow and evidence](../development/catalog-product-lifecycle.md). Independent catalog reviews, current versions, retirement, explicit undated lots and signed supply multiples passed. Opened-container use, checkout and procurement acceptance remain with M8.4b, M10 and M12. |
| [x] Locally verified | M9.4 Stocktake, transfer discrepancies and reorder proposals | [Workflow and evidence](../development/stocktake-transfer-and-reorder.md). Blind counts across a cutoff, independent variance review, partial dispatch, shortage review and explained reorder proposals passed on disposable PostgreSQL. Signed-in branch staff acceptance and procurement remain open. |

### M10 delivery slices

| Status | Slice | Boundary |
| --- | --- | --- |
| In progress - ledger tax basis locally verified | M10.1 Approved prices | [Plan](../development/pricing-plan.md). Versioned prices with independent approval, price lookup and one price and tax calculation. No checkout. |
| Planned | M10.2 Connected cash sale | Cart, stock hold, cash and change, receipt, and one sale posted to stock and Accounting. Needs DEC 12. |
| Planned | M10.3 Price exceptions | Named approval tied to one line, amount, reason and expiry. |
| Planned | M10.4 Offline cash sale | Signed prices on the till and a sale that survives a restart and a lost reply. |

### Keeping the checklist current

Before starting a slice, identify its milestone/child ID, SRS IDs, dependency decisions, concrete outputs and exit checks. Change its status to In progress only when that work starts. At completion, record the tested boundary, evidence link, commit and remaining gates here; update 08's affected requirement rows in the same change. Preserve earlier checkpoints as dated history.

Use this reader path: this checklist for **where we are and what is next**; 08 for **which requirement is still open and why**; the linked development record for **how the implemented workflow operates and what was verified**. Update the root PLAN/strategy summaries without creating a competing queue. Do not select the next feature by alphabetically processing docs/development.

## Confirmed decisions

| ID | Confirmed scope |
| --- | --- |
| CONF 01 | Product names are LlanPharm and LlanHealth with LlanPharm delivered first |
| CONF 02 | Initial customer is a pharmacy chain with several branches |
| CONF 03 | Each till must work independently offline and synchronize later |
| CONF 04 | Product is multi-tenant SaaS |
| CONF 05 | Staff work onsite and web or PWA delivery receives priority |
| CONF 06 | Windows is the first till environment to support and certify |
| CONF 07 | Dedicated mobile apps and customer ordering are lower priority |
| CONF 08 | StarterTemplate is the cloud baseline after documentation |
| CONF 09 | Arbitrary supported split tender combinations and pharmacy specific stock and prescription detail are required |
| CONF 10 | Maximum offline duration is 12 hours per working shift, confirmed 30 November 2026 |
| CONF 11 | Signed stock budgets may be delivered through read-only device-proof endpoints; management requires MFA and stock.allocate, and expiry/revocation does not release stock, approved 30 November 2026 |
| CONF 12 | Kenya is the first pilot and target market, confirmed 1 December 2026 |

## Proposed decisions requiring review

| ID | Decision and proposed position | Owner and deadline |
| --- | --- | --- |
| DEC 01 | ISD means Initial System Design in this pack | Product owner before baseline approval |
| DEC 02 | Implemented architecture: standalone Blazor WebAssembly PWA plus connected Blazor portal; full durability/hardware certification remains open | Architect and operations, M16/M18 |
| DEC 03 | Resolved for this clone: owner selected PostgreSQL during completed rename, recorded 29 November 2026 in the clone record | Product owner/operations; preserve selected provider |
| DEC 04 | Finite signed till stock budgets and reservation/device-delivery boundary approved by owner on 30 November 2026; technical consumption/settlement implemented in M6; sale integration, professional scope and recovery remain open | Inventory owner, M7/M10/M16 before pilot |
| DEC 05 | Maximum offline duration 12 hours per working shift confirmed by owner on 30 November 2026; high risk workflow restrictions remain under review | Pharmacist security and operations before pilot |
| DEC 06 | Moving weighted average costing by legal entity and product | Accountant before inventory and ledger implementation |
| DEC 07 | Define fiscal provider route merchant registrations and outage document policy | Tax owner before production integration |
| DEC 08 | Confirm authorized catalog interaction data rights update and freshness rules | Pharmacist and data steward before import |
| DEC 09 | Select Windows browser scanner printer and label hardware matrix | Branch operations before PWA certification |
| DEC 10 | Define professional roles restricted medicine rules partial supply approvals and return disposition | Pharmacist before clinical acceptance |
| DEC 11 | Confirm cloud and local disaster recovery tolerances including unsent data | Operations and product owner before pilot |
| DEC 12 | Choose coordinated cloud transaction mechanism within context boundaries | Architect before checkout implementation |
| DEC 13 | Define pricing plans branch and till capacity trials proration and module dependencies | Commercial owner before billing activation |
| DEC 14 | Define legal entity structure credit scope tax rounding period locks and opening balances | Accountant and tax owner before migration |
| DEC 15 | Approve pilot scale performance targets client support windows and protocol compatibility | Product owner and engineering before load acceptance |
| DEC 16 | Verify latest stable supported .NET and C# against template dependencies and licenses | Architect before baseline build |

Changing a proposal must update affected requirements design tests and traceability. Decisions need date actor outcome evidence and consequences. Unresolved clinical tax retention or stock authority decisions block only the related production workflow; independent documentation and platform setup can proceed.

## StarterTemplate adoption procedure

Historical adoption procedure: the clone/rename has already completed; see the [clone record](../development/llanpharm-clone-record.md). Do not rerun rename or reset this product history as a delivery step. The following procedure describes the original adoption/reusable setup, not current pending work.

Use the upstream instructions [SRC 03] at the exact revision selected for cloning. The README and setup describe IAM Shared and ControlPlane plus rename and downstream verification requirements. A document review is not a certification of the template or the downstream runtime.

At initial planning, the separate documentation workspace had no chosen clone destination. That checkpoint is superseded by the completed E:\Projects\LlanPharm clone. Preserve both workspaces and existing Git history. A downstream remote was not configured at the latest implementation checkpoint; this plan does not authorize pushing to the upstream template.

Clone from https://github.com/LlanSys/starter-template.git rather than copying E Repos StarterTemplate. Record the cloned commit SHA and upstream URL before history reset. Read AGENTS.md PLAN.md PLAN_EXECUTION_STRATEGY.md and relevant architecture and setup files at that revision. Do not depend on BaseTemplate or a separate extraction commit.

Proposed identity is NewName LlanPharm and NamespacePrefix LP. DatabaseProvider must be selected explicitly under DEC 03. Preview scripts/rename-template.ps1 with WhatIf and ResetGitHistory review the output then run the mutation in the fresh clone. The reset belongs only to that clean template clone never this documentation workspace or an unrelated checkout. In an automated noninteractive invocation use Confirm false only after inspecting the preview as documented upstream.

The script creates fresh application identity and history and allocates local settings within its documented limits. Verify project names namespace prefixes UserSecretsId values ports Docker project and volumes Data Protection application name cache prefixes storage and deployment names. Finalize DataProtection ApplicationName before accounts or protected data exist. Supply new secrets; never copy another product's local env or credentials.

Attach only the intended downstream remote. Keep Azure deployment disabled while configuring targets. Do not push pharmacy code to StarterTemplate. Run restore builds unit and architecture tests for renamed projects and selected provider integration tests. Apply fresh ControlPlane IAM and Shared migrations in documented order against a new application database. Record actual command output and environment.

Complete downstream tenant KYC invitation MFA session access and two tenant isolation acceptance. Live Google Microsoft passkey cloud payment messaging recovery and deployment checks are separate where enabled. Use the full downstream checklist rather than assuming rename finishes setup.

## Delivery stages

| Stage | Deliverable | Current status | Exit evidence |
| --- | --- | --- | --- |
| 0 | Reconciled BRS SRS ISD and supporting specifications | Documented; professional/business policy review remains open | Scope agreement and named unresolved policy owners |
| 1 | Clean renamed StarterTemplate clone | Clone/local developer baseline verified; pharmacy/deployed acceptance remains open | Source SHA identity inventory builds tests fresh migrations tenant checks |
| 2 | Offline client and hardware proof | Partial - M1/M2/M4/M5/M6 technical evidence; M16/M18 release gates open | Local transaction restart duplicate replay storage limit grant and actual print/recovery evidence |
| 3 | Chain structure catalog procurement and stock | Partial - M2/M3/M4/M5/M6 foundations; M9/M12/M13/M14 completion open | Verified imports opening stock branch transfers procurement and reconciliation |
| 4 | Prescription sales split tender and local journals | Partial - M7.1 and M8.1 locally verified; M7.2, remaining M8 and M10/M11/M14 open; inventory use alone does not close it | Professional workflow review and failure recovery scenarios |
| 5 | Cloud sync payments fiscal and accounting | Partial technical inventory sync only; M10-M17 business/provider gates open | Duplicate and late event handling provider and period reconciliation |
| 6 | Chain pilot operations and recovery | Planned - M19 after M16/M17/M18 and business exits | Multi branch acceptance training restore rehearsal and rollback plan |
| Later | Customer ordering mobile advanced insurance or LlanHealth | Deferred by confirmed initial scope | New requirements and separate acceptance |

Each stage is reviewed before the next dependent stage proceeds. Stage 2 is deliberately early because the web storage and stock authority assumptions can change the design.

## Risks and mitigations

| Risk | Consequence | Required response |
| --- | --- | --- |
| Unrestricted disconnected stock use | Physical oversupply discovered too late | Finite exclusive rights with demonstrated surrender and recovery |
| Browser data deletion or device loss | Unsynchronized sales and evidence lost | Agree residual risk and validate managed devices recovery or alternate storage |
| Stale recall or revoked authority | Continued action before reconnection | Bounded offline policy freshness controls and professional limits |
| Provider capability assumed from a generic abstraction | Payment or fiscal failures in production | Merchant specific sandbox and live acceptance |
| Catalog examples treated as verified master data | Incorrect medicine product or packaging | Provenance rights verification and steward approval |
| Legacy BRD treated as exhaustive | Missing credit notes attachments and failure behavior | Reconciled requirements and traceability |
| Broad scope delays safe end to end delivery | Many incomplete screens no reliable workflow | Prove one vertical operational path then expand |
| Cloud restore revives old authority | Duplicate stock payment or accounting effects | Fenced recovery and independently reconciled watermarks |

## Baseline review and change control

Review BRS with the product owner and pilot branch lead SRS with implementation and QA ISD and offline design with architecture and security clinical policies with a pharmacist and financial fiscal policies with an accountant and tax owner. Capture review outcomes without assuming professional sign off from software tests.

Changes retain requirement IDs unless meaning is replaced. Record superseded requirements and migration consequences. Update the requirement traceability and acceptance scenarios in the same change. Documentation version 0.1 does not supersede the legacy BRDs as an approved contract until an approval record exists.

## Historical implementation checkpoints

The following dated entries preserve what was known at each milestone. Their phrases such as next or remains open describe that checkpoint. The current checklist above and latest linked evidence supersede historical pending statements.

### Implementation checkpoint 29 November 2026

The owner completed clone naming and PostgreSQL selection at E:\Projects\LlanPharm. DEC 03 is resolved for this clone. Baseline developer builds and tests have passed; application database, identity browser and deployed acceptance remain pending. A separate PWA client and local storage proof implement part of Stage 2 without enabling real sales. See [implementation evidence](../development/offline-till-foundation.md). Other proposed clinical, financial, retention and offline authority policies remain open.

### Enrollment implementation checkpoint

Initial chain/branch/till enrollment now has explicit chain permissions, a management screen, P-256 browser proof, hashed single-use invitations, tenant-isolated PostgreSQL persistence, revocation and local receipt binding. Implementation and local verification are complete: 302 unit, 68 architecture, nine scoped integration and 14 storage-browser cases passed; a dedicated rerun also proves enrollment retry after an actual browser process restart. See [milestone evidence](../development/branch-till-enrollment.md). This does not close all Stage 2 failure proofs, authorize real checkout, or resolve clinical/financial decisions. Branch staff scope and legal ownership remain subsequent product work.


### Legal ownership, catalog and stock checkpoint — 30 November 2026

Implementation milestone 3 is complete as a Stage 3 foundation slice. Operations now owns legal entities, fixed initial branch ownership/time zones, reviewed local catalog and exact packs, opening-stock preview/import, atomic quantity ledgers, count adjustment review, restrictions/quarantine and same-owner transfer custody with partial receipts. Operation replay and normalized source-reference uniqueness prevent duplicate quantity effects, including after browser operation state is lost.

Local verification passed: full Release build, 308 unit, 69 architecture and 11 stock PostgreSQL/API/component cases; eight existing enrollment/readiness regressions also passed earlier in the milestone. Desktop/narrow static component layouts were inspected. See [scope, migration/run instructions, tradeoffs and evidence](../development/catalog-stock-foundation.md). Human signed-in acceptance and deployment remain separate.

This does not complete Stage 3 procurement, catalog lifecycle, non-expiring-stock policy, valuation, financial opening balances or stocktake orchestration. Signed bounded stock/staff authority remains the next dependent slice before real independent offline checkout. Clinical, tax, retention and recovery decisions remain under their existing owners.

### Signed allocation checkpoint — 30 November 2026

[Milestone 4](../development/signed-stock-allocations.md) is implemented and locally verified: 316 unit, 71 architecture, 30 PostgreSQL/API/migration/browser and 19 Edge module/storage cases passed, plus final component/layout checks. The owner confirmed the fixed 12-hour working-shift maximum and explicitly approved the device-proof API and reservation rules. Signed budgets remain separate from consumable sale authority. Expiry/revocation cannot release stock; consumption, settlement, staff/professional authorization and restore fencing remain prerequisite work before checkout/pilot acceptance. No application database or deployment was changed.

### Unused budget return checkpoint — 30 November 2026

[Implementation milestone 5](../development/unused-stock-budget-returns.md) completes a bounded unused-budget surrender path within Stages 2/3: durable source freeze, fresh P-256 installation proof, existing MFA/stock.allocate manager completion, exact full-window manifest checks, retained signed receipt and reservation release without physical stock movement. Lost acknowledgements remain frozen across offline browser restart and recover through existing read-only delivery. Only the original never-consumable budget policy is supported; sale consumption and lost/revoked-device recovery are refused.

Local evidence passed: full Release build, 323 unit, 72 architecture, 40 scoped PostgreSQL/API/migration/published-browser and 25 Edge storage/protocol cases. The additive Operations migration was applied only to disposable test databases. No application database or deployment changed. This does not complete SRS-INV-05, Stage 4 sales or Stage 5 synchronization. Offline staff/professional authorization, consumable-grant settlement, restore fencing and pilot/business acceptance remain open.

### Offline staff and consumption checkpoint — 1 December 2026

[Implementation milestone 6](../development/offline-staff-and-consumption.md) implements technical staff authorization, separately consumable stock rights, signed offline quantity journals, idempotent stock ingestion and final-watermark settlement. It preserves the owner-confirmed twelve-hour window and all unresolved professional, financial and recovery decisions. Existing budget-only windows are not promoted. Local verification passed: full Release build/publish, 330 unit, 72 architecture, 52 distinct scoped integration/component/browser cases, 25 Edge regressions and desktop/narrow layout checks. The evidence record preserves the corrected component fixture rerun. Source migrations have not been applied to an application database.

This advances the Stages 2/3 inventory foundation. It does not complete delivery Stage 6, professional dispensing, sales/invoices/payments, procurement, valuation, lost/revoked-device recovery, measured pilot workload or deployed restore. The next business slice must define and enforce the pharmacist's policy before exposing dispensing or checkout.
