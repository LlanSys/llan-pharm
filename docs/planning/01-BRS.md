# LlanPharm Business Requirements Specification

Version 0.1 | 29 November 2026 | Status For review | Document BRS

## Purpose and business outcome

LlanPharm will support pharmacy chains through one multi-tenant SaaS product. Each chain needs central oversight while its branches dispense medicines and collect money onsite. Each registered till must continue approved sales and dispensing independently when disconnected, preserve completed work locally and synchronize when connectivity returns.

The business objective is attributable stock and financial activity, reliable dispensing records and timely reconciliation. Software can prevent specified invalid actions and expose discrepancies. It cannot guarantee that theft, physical losses, clinical errors, or device failures never occur.

## Confirmed product boundary

The initial target is a pharmacy chain with several branches. Tenants represent customer organizations; branches normally belong to their chain tenant. A tenant may require more than one legal entity and fiscal registration; the first pilot arrangement must be established before integration configuration.

The staff product is web first. Windows browsers and installed desktop PWAs receive initial checkout certification. A PWA is a delivery model for desktop as well as mobile. Native mobile apps, customer ordering, delivery apps, SHA claims, insurance adjudication, inpatient administration, laboratory, and radiology workflows are deferred. LlanHealth integration is a future contract boundary rather than an instruction to implement an HMIS.

## Stakeholders and authority

| Stakeholder | Business responsibility | Required boundary |
| --- | --- | --- |
| LlanSys platform operator | Tenant onboarding, subscription, and support | No automatic access to clinical records |
| Chain owner or administrator | Branches, staff, plans, and commercial settings | Administrative authority does not confer clinical qualification |
| Superintendent or authorized pharmacist | Prescription verification, dispensing policy, recalls, and restricted stock | Named professional actions with evidence |
| Dispenser or pharmacy technician | Delegated prescription preparation and supply | Qualification and supervision rules require professional review |
| Branch manager | Branch control, shifts, approvals, and exceptions | Chain and branch scopes remain explicit |
| Cashier | Collection, receipts, and drawer declaration | Cannot authorize clinical supply or alter posted records |
| Storekeeper or procurement staff | Orders, receipts, custody, transfers, and counts | Separate approval where the staffing model permits |
| Accountant | Supplier, customer, tax, settlement, and ledger reconciliation | Cannot silently change physical stock or dispensing records |
| Patient or buyer | Receives supply instructions and receipt | Access and identification depend on the transaction |
| Provider and regulator | Payment, fiscal, terminology, and compliance services | Separate acceptance and certification evidence |

Small branches may assign several roles to one person. The system must still record the capacity used and restrict self approval for defined high risk operations. Required separation and emergency exceptions are proposed policies in DEC 10.

## Business requirements

| ID | Required outcome | Business owner |
| --- | --- | --- |
| BR 01 | Isolate each chain and support branch scoped work plus authorized chain oversight | Product owner |
| BR 02 | Identify medicines, consumables, packs, and batches accurately using governed reference data | Catalog steward |
| BR 03 | Preserve prescriptions, professional review, partial fulfillment, and clear supply instructions | Pharmacist |
| BR 04 | Account for purchasing, receiving, supplier obligations, returns, and free goods | Procurement lead |
| BR 05 | Reconstruct stock custody, quantity, and value across branches, locations, and batches | Inventory lead |
| BR 06 | Complete permitted till work independently offline without duplicating shared selling authority | Product owner |
| BR 07 | Record actual prices, discounts, and attributable approvals within approved commercial rules | Chain owner |
| BR 08 | Allocate arbitrary supported tender combinations accurately and reconcile receipts and settlements | Finance lead |
| BR 09 | Issue and correct fiscal documents through an approved Kenyan integration arrangement | Tax owner |
| BR 10 | Produce balanced traceable accounting and explain stock, sales, cash, and settlement differences | Accountant |
| BR 11 | Surface branch performance, freshness, queues, and unresolved exceptions to responsible staff | Chain operations |
| BR 12 | Restrict sensitive business and health information using attributable current authority | Privacy and security owner |
| BR 13 | Recover cloud and local operations without hiding unsynchronized work or lost authority | Operations lead |
| BR 14 | Extend StarterTemplate within its boundaries and retain future integration options | Architect |
| BR 15 | Onboard tenants and manage plans, entitlements, and device lifecycle predictably | Platform owner |
| BR 16 | Support fast accessible keyboard driven checkout and tested Windows peripherals | Branch operations |
| BR 17 | Release capabilities only after relevant professional, provider, and operational validation | Product owner |
| BR 18 | Import opening data with evidence and reconcile it before operational cutover | Migration lead |

All business requirements are initial release outcomes except future integration implementations under BR 14. Individual SRS priorities distinguish mandatory behavior from optional feature depth.

## Initial release capabilities

The initial product includes catalog governance, OTC and prescription workflows, purchasing, goods receipt, supplier records batch inventory, stockroom and counter locations, interbranch transfers, pricing, split tender, returns, shifts, fiscal integration, automatic accounting, and chain reporting. Branch management and offline till operation are foundational for this pilot rather than postponed add-ons.

Core pricing is proposed as a fixed subscription with included capacity and possible additional branch or till charges. Turning off a core feature does not automatically reduce the fee. Prices, allowances, trials, and proration are unresolved commercial decisions. Safety, audit, and reconciliation protections must not disappear when an optional reporting module is disabled.

Full statutory accounting advanced wholesale capabilities and credit depth require scope confirmation. Automatic postings reconciliation and basic debtor and supplier control remain part of operational integrity. Corporate or patient credit must remain unavailable until approved limits and an offline policy exist.

## Primary workflows

### Tenant and branch setup

A platform operator completes customer onboarding and KYC through the retained platform workflow. A chain administrator configures legal entities, branches, locations, named users, and operational policies. A till is enrolled online to one approved tenant and branch installation identity. It receives scoped data, permissions, policy versions, and stock authority. Initial setup and first sign in require connectivity.

### Purchasing and receiving

Procurement raises an order or records a permitted direct purchase. Receiving records actual quantities, packs, batches, expiry, supplier delivery and invoice references, purchase prices, taxes, discounts, and free goods. Differences remain explicit. Acceptance adds eligible stock to the receiving location; quarantine can defer availability. Supplier invoice matching establishes the payable or clears a goods received not invoiced balance.

### Stock movement and replenishment

Branches and dispensing locations request stock. An approved issue reduces source custody and establishes goods in transit. The destination records its actual receipt separately. Partial receipt, shortages, damage, and cancellation require governed resolution. A branch cannot consume stock merely because it appears in a last known chain balance.

### Prescription and supply

Staff identify the patient where required record or attach the prescription and capture prescriber details. Authorized professionals verify the regimen, restrictions, and supply. The system proposes quantities only where conversion is supported and transparent. The dispensing event identifies exact products, packs, batches, quantities, labels, and remaining prescription balance. Professional review governs substitution, partial supply, and restricted medicines.

### Checkout and shift close

Checkout records actual selling prices, approved exceptions, payment allocation, and dispensing authority. Cash can complete offline under valid local policy. Electronic payment confirmation and credit require their own evidence or assigned authority. The local transaction commits before success is shown or a receipt is printed. A shift may close locally with pending synchronization disclosed. Finance reconciles cash declarations provider receipts, settlements, and accounting separately.

### Returns recall and recovery

A return references its original transaction and records financial treatment and physical disposition separately. Returned medicine remains quarantined until an authorized release decision. A recall identifies affected batches locations and known recipients. Offline devices can only apply the recall after receiving it; freshness policy limits exposure. Device loss triggers recovery and investigation rather than silent reassignment of unknown stock rights.

## Business invariants

Stock authority must never be allocated twice. A completed sale must retain its facts even when a later synchronization check needs review. Posted stock and accounting history is corrected through linked entries. Clinical authority depends on assigned professional permissions rather than ownership labels.

Money received is not identical to revenue. Supplier cost is not selling price. Provider confirmation is not bank settlement. Headquarters reports must disclose offline branches and their data age. Patient and prescription data is limited to justified work rather than copied to every device.

## Success measures and acceptance

The pilot must demonstrate no duplicate business effects under repeated synchronization, no overselling within issued allowances, no cross tenant access, and recoverable pending work after an application restart. Every test stock movement and payment allocation must reconcile to its ledger and source document. These are acceptance expectations rather than measured production results.

The owner confirmed a maximum offline window of 12 hours per working shift on 30 November 2026. Other speed, capacity, availability and recovery targets remain proposed in the SRS; professional or payment rules may require connectivity sooner. The pilot chain, pharmacist, accountant, tax owner, and operations lead must validate their respective workflows. No claim of complete regulatory compliance is made by the existence of this specification.

## Legacy document reconciliation

Both legacy BRDs remain source records. This specification restores prescription attachments, credit notes, bonus quantities, and non-functional requirements omitted in version 1.1. It retains arbitrary split tenders and optional dual ICD support. It replaces the simple universal dose formula blanket medicine tax assumptions, shared supervisor PINs, unrestricted offline selling, and promises of zero leakage with explicit governed requirements.

## Dependencies and exclusions

Delivery depends on verified catalog rights, professional policy review, fiscal provider access, payment merchant configuration, supported Windows hardware, and cloud and device recovery procedures. Online ordering can later reserve stock and create picking work but must not bypass prescription verification. An initial customer ordering or native mobile application is not required for the staff pilot.
