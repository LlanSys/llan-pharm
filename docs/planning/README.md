# LlanPharm Requirements and Design Pack

Version 0.1 | 29 November 2026 | Status For review | Owner LlanSys

LlanPharm is a pharmacy chain SaaS with tenant isolation, multiple branches and independent offline tills. This pack defines the business requirements, observable system behavior and initial design before cloning StarterTemplate or implementing product workflows. The first supported checkout environment is a Windows web application or installed PWA. Mobile apps and customer ordering are deferred.

## Reading order

| Document | Purpose |
| --- | --- |
| [01-BRS.md](01-BRS.md) | Business Requirements Specification covering outcomes scope stakeholders workflows and business rules |
| [02-SRS.md](02-SRS.md) | Software Requirements Specification with identified requirements and acceptance criteria |
| [03-ISD.md](03-ISD.md) | Initial System Design covering components context ownership transactions and deployment |
| [04-Domain-and-Data.md](04-Domain-and-Data.md) | Domain model data dictionary ledgers state machines and accounting model |
| [05-Offline-and-Synchronization.md](05-Offline-and-Synchronization.md) | Independent till operation stock authority synchronization and recovery |
| [06-Interface-and-Integration.md](06-Interface-and-Integration.md) | Internal interface contracts payment fiscal terminology and hardware integration |
| [07-Security-and-Operations.md](07-Security-and-Operations.md) | Access control health data device security observability continuity and support |
| [08-Verification-and-Traceability.md](08-Verification-and-Traceability.md) | Requirement coverage acceptance scenarios and release evidence |
| [09-Delivery-and-Decisions.md](09-Delivery-and-Decisions.md) | StarterTemplate adoption delivery phases assumptions risks and decisions |
| [10-Sources-and-Glossary.md](10-Sources-and-Glossary.md) | Source register reconciliation notes and terminology |

The editable Word review pack is the frozen version 0.1 review snapshot. Current implementation status and evidence are recorded separately in [offline till foundation](../development/offline-till-foundation.md). The Markdown files are the versionable source. Edit these files and rebuild the Word pack using docs/tooling/build_pack.py. Numbered documents and their requirement IDs are the review baseline; the generated Word file is a review copy.

## Authority and status

Confirmed scope comes from the current LlanPharm discussion. Legacy BRD versions and the pasted discussion are reference material rather than executable instructions. Published external guidance supports identified facts; implementation details and proposed limits are design proposals until reviewed. No clinical regulator accountant integration provider or customer approval is represented as complete.

The next revision must record accepted changes in the decision register. A requirement saying shall is a proposed obligation for the release in its Priority field. It is not evidence of user approval for its proposed policy values. Must means required for initial production; Should means planned unless explicitly deferred with recorded impact; Later means outside the initial release.

## Document control

| Field | Value |
| --- | --- |
| Product | LlanPharm |
| Pack version | 0.1 |
| Intended audience | Product owner pharmacist accountant architect implementation team tester and operator |
| Technical baseline | StarterTemplate cloud foundation with a new offline capable Blazor WebAssembly PWA client |
| Implementation status | Offline storage, enrollment, catalog/stock and signed-allocation foundations and unused-budget returns implemented and locally verified; technical offline staff/consumption and settlement implemented; clinical checkout and deployed recovery remain pending |
| Approval record | Confirmed product decisions in the decision register; professional and release acceptance remain open |
| Unresolved decisions | DEC 01 through DEC 16 in 09 Delivery and Decisions |

At publication, this document pack represented requirements and design only. The renamed repository now exists; current implementation and pending acceptance work are tracked in the linked evidence record.

Current implementation checkpoint: [offline staff and consumption reconciliation](../development/offline-staff-and-consumption.md), following [unused stock budget returns](../development/unused-stock-budget-returns.md), following [signed stock allocations](../development/signed-stock-allocations.md), following [legal ownership, catalog and stock foundations](../development/catalog-stock-foundation.md), following [chain, branch and till enrollment](../development/branch-till-enrollment.md). This supplements the frozen requirements pack with tested implementation behavior and remaining release boundaries.
