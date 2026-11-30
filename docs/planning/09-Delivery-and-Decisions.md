# LlanPharm Delivery Plan and Decision Register

Version 0.1 | 29 November 2026 | Status Proposed plan | Document DDP

## Delivery intent

Complete the documentation baseline before cloning or implementing product workflows. This pack is a reviewable starting specification. Review resolves operational and professional policy without treating every proposal as an already approved instruction. No dates staffing costs subscriptions or regulatory approvals are invented.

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

## Proposed decisions requiring review

| ID | Decision and proposed position | Owner and deadline |
| --- | --- | --- |
| DEC 01 | ISD means Initial System Design in this pack | Product owner before baseline approval |
| DEC 02 | Use Blazor WebAssembly PWA for tills retaining connected Blazor portal | Architect after durability and hardware proof |
| DEC 03 | Select one cloud database provider PostgreSQL proposed SQL Server alternative | Product owner and operations before clone rename |
| DEC 04 | Finite signed till stock budgets and reservation/device-delivery boundary approved by owner on 30 November 2026; authorized consumption and settlement remain separate gates | Inventory owner before checkout and pilot |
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

Use the live upstream instructions [SRC 03] at the exact revision selected for cloning. The README and setup describe IAM Shared and ControlPlane plus rename and downstream verification requirements. A document review is not a certification of the template or the downstream runtime.

The current workspace already contains documentation in an otherwise uncommitted repository. Do not clone over it or delete its Git metadata. Choose a clean destination and preserve this pack for a deliberate copy into the downstream repository after rename. Destination and downstream remote are not yet specified.

Clone from https://github.com/LlanSys/starter-template.git rather than copying E Repos StarterTemplate. Record the cloned commit SHA and upstream URL before history reset. Read AGENTS.md PLAN.md PLAN_EXECUTION_STRATEGY.md and relevant architecture and setup files at that revision. Do not depend on BaseTemplate or a separate extraction commit.

Proposed identity is NewName LlanPharm and NamespacePrefix LP. DatabaseProvider must be selected explicitly under DEC 03. Preview scripts/rename-template.ps1 with WhatIf and ResetGitHistory review the output then run the mutation in the fresh clone. The reset belongs only to that clean template clone never this documentation workspace or an unrelated checkout. In an automated noninteractive invocation use Confirm false only after inspecting the preview as documented upstream.

The script creates fresh application identity and history and allocates local settings within its documented limits. Verify project names namespace prefixes UserSecretsId values ports Docker project and volumes Data Protection application name cache prefixes storage and deployment names. Finalize DataProtection ApplicationName before accounts or protected data exist. Supply new secrets; never copy another product's local env or credentials.

Attach only the intended downstream remote. Keep Azure deployment disabled while configuring targets. Do not push pharmacy code to StarterTemplate. Run restore builds unit and architecture tests for renamed projects and selected provider integration tests. Apply fresh ControlPlane IAM and Shared migrations in documented order against a new application database. Record actual command output and environment.

Complete downstream tenant KYC invitation MFA session access and two tenant isolation acceptance. Live Google Microsoft passkey cloud payment messaging recovery and deployment checks are separate where enabled. Use the full downstream checklist rather than assuming rename finishes setup.

## Delivery stages

| Stage | Deliverable | Exit evidence |
| --- | --- | --- |
| 0 | Reconciled BRS SRS ISD and supporting specifications | Scope agreement and named unresolved policy owners |
| 1 | Clean renamed StarterTemplate clone | Source SHA identity inventory builds tests fresh migrations tenant checks |
| 2 | Offline client and hardware proof | Local transaction restart duplicate replay storage limit grant and print evidence |
| 3 | Chain structure catalog procurement and stock | Verified imports opening stock branch transfers and reconciliation |
| 4 | Prescription sales split tender and local journals | Professional workflow review and failure recovery scenarios |
| 5 | Cloud sync payments fiscal and accounting | Duplicate and late event handling provider and period reconciliation |
| 6 | Chain pilot operations and recovery | Multi branch acceptance training restore rehearsal and rollback plan |
| Later | Customer ordering mobile advanced insurance or LlanHealth | New requirements and separate acceptance |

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

## Implementation checkpoint 29 November 2026

The owner completed clone naming and PostgreSQL selection at E:\Projects\LlanPharm. DEC 03 is resolved for this clone. Baseline developer builds and tests have passed; application database, identity browser and deployed acceptance remain pending. A separate PWA client and local storage proof implement part of Stage 2 without enabling real sales. See [implementation evidence](../development/offline-till-foundation.md). Other proposed clinical, financial, retention and offline authority policies remain open.

## Enrollment implementation checkpoint

Initial chain/branch/till enrollment now has explicit chain permissions, a management screen, P-256 browser proof, hashed single-use invitations, tenant-isolated PostgreSQL persistence, revocation and local receipt binding. Implementation and local verification are complete: 302 unit, 68 architecture, nine scoped integration and 14 storage-browser cases passed; a dedicated rerun also proves enrollment retry after an actual browser process restart. See [milestone evidence](../development/branch-till-enrollment.md). This does not close all Stage 2 failure proofs, authorize real checkout, or resolve clinical/financial decisions. Branch staff scope and legal ownership remain subsequent product work.


## Legal ownership, catalog and stock checkpoint — 30 November 2026

Implementation milestone 3 is complete as a Stage 3 foundation slice. Operations now owns legal entities, fixed initial branch ownership/time zones, reviewed local catalog and exact packs, opening-stock preview/import, atomic quantity ledgers, count adjustment review, restrictions/quarantine and same-owner transfer custody with partial receipts. Operation replay and normalized source-reference uniqueness prevent duplicate quantity effects, including after browser operation state is lost.

Local verification passed: full Release build, 308 unit, 69 architecture and 11 stock PostgreSQL/API/component cases; eight existing enrollment/readiness regressions also passed earlier in the milestone. Desktop/narrow static component layouts were inspected. See [scope, migration/run instructions, tradeoffs and evidence](../development/catalog-stock-foundation.md). Human signed-in acceptance and deployment remain separate.

This does not complete Stage 3 procurement, catalog lifecycle, non-expiring-stock policy, valuation, financial opening balances or stocktake orchestration. Signed bounded stock/staff authority remains the next dependent slice before real independent offline checkout. Clinical, tax, retention and recovery decisions remain under their existing owners.

## Signed allocation checkpoint — 30 November 2026

[Milestone 4](../development/signed-stock-allocations.md) is implemented and locally verified: 316 unit, 71 architecture, 30 PostgreSQL/API/migration/browser and 19 Edge module/storage cases passed, plus final component/layout checks. The owner confirmed the fixed 12-hour working-shift maximum and explicitly approved the device-proof API and reservation rules. Signed budgets remain separate from consumable sale authority. Expiry/revocation cannot release stock; consumption, settlement, staff/professional authorization and restore fencing remain prerequisite work before checkout/pilot acceptance. No application database or deployment was changed.

## Unused budget return checkpoint — 30 November 2026

[Implementation milestone 5](../development/unused-stock-budget-returns.md) completes a bounded unused-budget surrender path within Stages 2/3: durable source freeze, fresh P-256 installation proof, existing MFA/stock.allocate manager completion, exact full-window manifest checks, retained signed receipt and reservation release without physical stock movement. Lost acknowledgements remain frozen across offline browser restart and recover through existing read-only delivery. Only the original never-consumable budget policy is supported; sale consumption and lost/revoked-device recovery are refused.

Local evidence passed: full Release build, 323 unit, 72 architecture, 40 scoped PostgreSQL/API/migration/published-browser and 25 Edge storage/protocol cases. The additive Operations migration was applied only to disposable test databases. No application database or deployment changed. This does not complete SRS-INV-05, Stage 4 sales or Stage 5 synchronization. Offline staff/professional authorization, consumable-grant settlement, restore fencing and pilot/business acceptance remain open.

## Offline staff and consumption checkpoint — 1 December 2026

[Implementation milestone 6](../development/offline-staff-and-consumption.md) implements technical staff authorization, separately consumable stock rights, signed offline quantity journals, idempotent stock ingestion and final-watermark settlement. It preserves the owner-confirmed twelve-hour window and all unresolved professional, financial and recovery decisions. Existing budget-only windows are not promoted. Local verification passed: full Release build/publish, 330 unit, 72 architecture, 52 distinct scoped integration/component/browser cases, 25 Edge regressions and desktop/narrow layout checks. The evidence record preserves the corrected component fixture rerun. Source migrations have not been applied to an application database.

This advances the Stages 2/3 inventory foundation. It does not complete delivery Stage 6, professional dispensing, sales/invoices/payments, procurement, valuation, lost/revoked-device recovery, measured pilot workload or deployed restore. The next business slice must define and enforce the pharmacist's policy before exposing dispensing or checkout.
