# LlanPharm Software Requirements Specification

Version 0.1 | 29 November 2026 | Status Proposed baseline | Document SRS

## Purpose and interpretation

This specification translates the BRS into observable software requirements. Each record has a stable identifier priority business parent design owner and acceptance criterion. Initial production requires Must items unless a scoped release change is recorded. Should items require explicit scheduling or deferral. Numeric targets and policy choices remain proposed until their decision records are resolved.

The acceptance criterion is the minimum observable outcome rather than the complete test suite. The verification plan adds adversarial concurrency integration and recovery scenarios. This baseline originally recorded proposed acceptance criteria. Current bounded implementation evidence and remaining acceptance gates are maintained in [08 Verification and Traceability](08-Verification-and-Traceability.md#traceability-matrix); wording a criterion here does not mark it passed. A completed local sale a cloud accepted sale an accounting posted sale and an accepted fiscal invoice are distinct states.

## Initial operating environment

The target is a pharmacy chain SaaS with independent offline tills. The owner confirmed Kenya as the first pilot and target market on 1 December 2026; actual professional policy acceptance remains separate. Windows web and installed PWA operation is first for certification. The connected management portal can retain Interactive Server rendering. Tills require local execution storage and explicit sync. Other operating systems staff mobile apps customer ordering insurance SHA and broader HMIS workflows are outside initial certification.

Currency defaults to KES for the pilot proposal but every monetary contract records currency. Branch timezone is configured and Nairobi is the initial regional assumption. Units tax rates and professional rules are versioned data rather than hard coded assumptions.

## Requirements

## Tenancy branches and enrollment

### SRS TEN 01 Tenant isolation

ID: SRS-TEN-01. Priority: Must. Business: BR 01. Design: 03-ISD.md.

The system shall isolate cloud APIs, jobs, caches, files, exports, sync operations, and local enrollments by resolved tenant authority.

Acceptance AT-TEN-01: A user from chain A cannot read or mutate chain B records through identifiers, files, exports, callbacks, or sync requests.

### SRS TEN 02 Branch authority

ID: SRS-TEN-02. Priority: Must. Business: BR 01. Design: 03-ISD.md.

The system shall scope access by authorized branch and provide chain wide views only to explicitly granted users.

Acceptance AT-TEN-02: A branch A user is denied a branch B write while an authorized chain user can obtain a scoped consolidated view.

### SRS TEN 03 Legal ownership

ID: SRS-TEN-03. Priority: Must. Business: BR 01. Design: 03-ISD.md.

The system shall associate each branch, invoice, merchant, and fiscal configuration with its owning legal entity.

Acceptance AT-TEN-03: Two entities using one tenant cannot accidentally issue under each other's fiscal registration.

### SRS TEN 04 Enrollment

ID: SRS-TEN-04. Priority: Must. Business: BR 15. Design: 03-ISD.md.

The system shall require online approved device enrollment and bind the local dataset to tenant, branch, device, and installation epoch.

Acceptance AT-TEN-04: Copying a bootstrap request cannot enroll a device into another branch or create a second active epoch without authorization.

### SRS TEN 05 Independent operation

ID: SRS-TEN-05. Priority: Must. Business: BR 06. Design: 03-ISD.md.

The system shall allow a prepared enrolled till to run permitted checkout workflows without cloud or branch LAN connectivity.

Acceptance AT-TEN-05: With WAN and LAN disabled a valid prepared till completes a cash transaction stores it and prints locally.

### SRS TEN 06 Device retirement

ID: SRS-TEN-06. Priority: Must. Business: BR 13. Design: 03-ISD.md.

The system shall expose pending work and outstanding grants before suspending retiring replacing or recovering a till.

Acceptance AT-TEN-06: A device with unknown consumption cannot return its stock allowance to the central pool through retirement alone.

### SRS TEN 07 Entitlements

ID: SRS-TEN-07. Priority: Must. Business: BR 15. Design: 03-ISD.md.

The system shall enforce module and capacity entitlements on APIs and downloaded offline policy as well as navigation.

Acceptance AT-TEN-07: Removing a menu does not grant or revoke API authority and an unauthorized module command is denied.

### SRS TEN 08 Named roles

ID: SRS-TEN-08. Priority: Must. Business: BR 12. Design: 03-ISD.md.

The system shall distinguish platform, chain, branch, professional, cashier, storekeeper, and financial permissions.

Acceptance AT-TEN-08: A tenant administrator without clinical permission cannot verify a prescription merely because of the administrator role.

### SRS TEN 09 Commercial activation

ID: SRS-TEN-09. Priority: Must. Business: BR 15. Design: 09-Delivery-and-Decisions.md. Proposed policy: DEC 13.

The system shall show the price and effective date require an authorized acceptance record check dependencies and preserve historical data when activating or disabling paid capabilities.

Acceptance AT-TEN-09: A staff navigation click cannot create an unapproved charge and disabling a capability cannot erase history or abandon unfinished obligations.

## Catalog units and reference governance

### SRS CAT 01 Ingredient and formulation

ID: SRS-CAT-01. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall represent combination ingredients, strengths, forms, routes, and release characteristics independently of commercial packs.

Acceptance AT-CAT-01: Two products sharing an ingredient but differing in release characteristics remain distinguishable during selection.

### SRS CAT 02 Commercial products and packs

ID: SRS-CAT-02. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall distinguish manufacturer, registration, commercial product, pack, barcode, and tenant purchasing policy.

Acceptance AT-CAT-02: Two pack sizes can share a formulation while scanning each selects its correct unit conversion.

### SRS CAT 03 Unit conversion

ID: SRS-CAT-03. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall use dimensionally valid versioned conversions between purchasing stock and supply units.

Acceptance AT-CAT-03: Receiving two packs of one hundred units adds two hundred base units and an incompatible volume to mass conversion is refused.

### SRS CAT 04 Container policy

ID: SRS-CAT-04. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall enforce per item whole container partial pack and opened container rules independently.

Acceptance AT-CAT-04: A whole container product cannot be sold as a fractional bottle through a fractional strip setting.

### SRS CAT 05 Source provenance

ID: SRS-CAT-05. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall record source, release, permitted use, verification, and import review before publishing reference records.

Acceptance AT-CAT-05: An unverified import remains distinguishable from a steward approved record and rejected rows have reasons.

### SRS CAT 06 Controlled additions

ID: SRS-CAT-06. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall permission gate local catalog additions and make global promotion an explicit reviewed operation.

Acceptance AT-CAT-06: A cashier cannot create an arbitrary medicine and a tenant local item is not silently published to other tenants.

### SRS CAT 07 Versioned restrictions

ID: SRS-CAT-07. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall retain effective dated registration, restriction, tax, and recall information without rewriting posted descriptions.

Acceptance AT-CAT-07: Updating a product description leaves an older receipt unchanged and new selections receive the new version.

### SRS CAT 08 Non medicine items

ID: SRS-CAT-08. Priority: Must. Business: BR 02. Design: 04-Domain-and-Data.md.

The system shall support devices, consumables, and general retail items without requiring irrelevant prescription fields.

Acceptance AT-CAT-08: A consumable can be purchased stocked and sold while medicine only validation remains applicable to medicines.

## Prescriptions professional review and supply

### SRS CLI 01 OTC and patient identity

ID: SRS-CLI-01. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall support permitted anonymous OTC purchases and patient identified prescription records with governed duplicate merging.

Acceptance AT-CLI-01: An OTC sale does not require diagnosis entry and a patient merge preserves both original transaction histories.

### SRS CLI 02 Prescription evidence

ID: SRS-CLI-02. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall record source, prescriber identifiers, validity, and protected prescription attachments with upload status.

Acceptance AT-CLI-02: A local supply with an attachment awaiting upload remains visible as evidence pending after synchronization.

### SRS CLI 03 Structured regimen

ID: SRS-CLI-03. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall represent fixed interval, calendar, PRN, taper, and multi segment regimens without forcing a universal quantity multiplier.

Acceptance AT-CLI-03: A PRN or taper regimen cannot acquire a misleading automatically confirmed quantity from the fixed daily formula.

### SRS CLI 04 Quantity explanation

ID: SRS-CLI-04. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall show conversion assumptions and require professional confirmation when quantity calculation is ambiguous.

Acceptance AT-CLI-04: A concentration or dose unit mismatch blocks automatic confirmation and displays the input needing review.

### SRS CLI 05 Safe instructions

ID: SRS-CLI-05. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall resolve ambiguous shorthand and generate reviewed plain language labels from actual prescribed instructions.

Acceptance AT-CLI-05: OD requires explicit interpretation and a label never adds after meals unless that instruction was entered and approved.

### SRS CLI 06 Professional verification

ID: SRS-CLI-06. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall record the authorized reviewer, substitution rationale, alerts, and release decision separately from cash collection.

Acceptance AT-CLI-06: Cashier payment cannot change an unverified prescription to professionally approved.

### SRS CLI 07 Partial fulfillment

ID: SRS-CLI-07. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall maintain prescribed, supplied, and remaining quantity and prevent competing offline use of the same fulfillment authority.

Acceptance AT-CLI-07: Two disconnected devices cannot both consume one centrally assigned prescription balance grant.

### SRS CLI 08 Safety information

ID: SRS-CLI-08. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall distinguish unknown allergy history from no known allergies and show the scope source and freshness of interaction checking.

Acceptance AT-CLI-08: When an interaction service is absent or stale the screen does not claim a comprehensive check passed.

### SRS CLI 09 Restricted medicines

ID: SRS-CLI-09. Priority: Must. Business: BR 17. Design: 04-Domain-and-Data.md.

The system shall apply professionally validated identification, prescriber, register, and approval rules by item and jurisdiction.

Acceptance AT-CLI-09: Configured restricted supply cannot bypass required evidence through the generic OTC workflow.

### SRS CLI 10 Diagnosis coding

ID: SRS-CLI-10. Priority: Must. Business: BR 03. Design: 04-Domain-and-Data.md.

The system shall support optional ICD-10 and ICD-11 lookup with system, release, source, certainty, and actor retained.

Acceptance AT-CLI-10: A saved code retains its original release and is not automatically replaced by a cross revision equivalent.

## Purchasing supplier control and receipt

### SRS PUR 01 Supplier governance

ID: SRS-PUR-01. Priority: Must. Business: BR 04. Design: 04-Domain-and-Data.md.

The system shall maintain authorized supplier identities, contacts, purchase terms, and applicable verification references.

Acceptance AT-PUR-01: An inactive supplier cannot receive a new order without the specified approval while historical documents remain readable.

### SRS PUR 02 Order lifecycle

ID: SRS-PUR-02. Priority: Must. Business: BR 04. Design: 04-Domain-and-Data.md.

The system shall record purchase requests, approved orders, revisions, and direct purchase exceptions without changing stock on ordering.

Acceptance AT-PUR-02: An approved order changes commitments but leaves on hand stock and inventory journals unchanged.

### SRS PUR 03 Actual receipt

ID: SRS-PUR-03. Priority: Must. Business: BR 04. Design: 04-Domain-and-Data.md.

The system shall capture delivered, accepted, rejected, quarantined, and short quantities by product pack batch and expiry.

Acceptance AT-PUR-03: A partial delivery increases accepted stock only by the actual eligible receipt quantity.

### SRS PUR 04 Free goods and costs

ID: SRS-PUR-04. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall retain paid and free quantities, discounts, freight, taxes and their approved unit cost treatment.

Acceptance AT-PUR-04: An invoice containing bonus units reconciles its total acquisition cost and accepted total quantity without losing the bonus quantity.

### SRS PUR 05 Invoice matching

ID: SRS-PUR-05. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall distinguish goods receipt from supplier invoicing and expose unmatched quantities and amounts.

Acceptance AT-PUR-05: A receipt before invoice posts to the selected clearing process and matching does not duplicate inventory.

### SRS PUR 06 Supplier correction

ID: SRS-PUR-06. Priority: Must. Business: BR 04. Design: 04-Domain-and-Data.md.

The system shall support supplier returns credit notes and payment allocations linked to original receipt and invoice.

Acceptance AT-PUR-06: A supplier credit reduces the appropriate payable without deleting the original purchase.

### SRS PUR 07 Opening import

ID: SRS-PUR-07. Priority: Must. Business: BR 18. Design: 04-Domain-and-Data.md.

The system shall validate opening stock, batch cost, supplier, and financial balances through a reviewable import and reconciliation.

Acceptance AT-PUR-07: Importing a duplicate batch row is rejected or explicitly merged with evidence and totals are approved before release.

## Inventory custody and conservation

### SRS INV 01 Movement ledger

ID: SRS-INV-01. Priority: Must. Business: BR 05. Design: 05-Offline-and-Synchronization.md.

The system shall append attributable stock movements and maintain reconcilable transactional balance projections.

Acceptance AT-INV-01: Rebuilding balances from opening and movement entries reproduces accepted projected quantities.

### SRS INV 02 Batch eligibility

ID: SRS-INV-02. Priority: Must. Business: BR 05. Design: 05-Offline-and-Synchronization.md.

The system shall exclude expired, recalled, quarantined, damaged, and otherwise blocked stock from supply eligibility.

Acceptance AT-INV-02: A blocked batch remains unavailable even when it has the earliest expiry and a positive physical balance.

### SRS INV 03 FEFO

ID: SRS-INV-03. Priority: Must. Business: BR 05. Design: 05-Offline-and-Synchronization.md.

The system shall allocate eligible batches by FEFO within the current till authority and record authorized exceptions.

Acceptance AT-INV-03: An offline allocation never silently spends another device's earlier expiry allowance.

### SRS INV 04 Stock grants

ID: SRS-INV-04. Priority: Must. Business: BR 06. Design: 05-Offline-and-Synchronization.md.

The system shall atomically reserve finite batch selling authority centrally and consume it once per local completed operation.

Acceptance AT-INV-04: Two simultaneous grant requests cannot allocate more than the unreserved eligible quantity.

### SRS INV 05 Grant surrender

ID: SRS-INV-05. Priority: Must. Business: BR 06. Design: 05-Offline-and-Synchronization.md.

The system shall close source authority with confirmed consumption before reallocating its remaining balance.

Acceptance AT-INV-05: A lost surrender acknowledgement leaves the source frozen and does not make both old and new grants spendable.

### SRS INV 06 Transfer custody

ID: SRS-INV-06. Priority: Must. Business: BR 05. Design: 05-Offline-and-Synchronization.md.

The system shall separate request, approval, issue, transit, receipt, and discrepancy resolution across locations and branches.

Acceptance AT-INV-06: A partial destination receipt leaves the short balance in an unresolved custody state instead of creating destination stock.

### SRS INV 07 Counts and adjustments

ID: SRS-INV-07. Priority: Must. Business: BR 05. Design: 05-Offline-and-Synchronization.md.

The system shall support blind counts a defined count cutoff movement reconciliation reason codes, and named variance approval.

Acceptance AT-INV-07: A sale during a count is reconciled using the cutoff and does not appear as an unexplained shortage.

### SRS INV 08 Returns and recalls

ID: SRS-INV-08. Priority: Must. Business: BR 05. Design: 05-Offline-and-Synchronization.md.

The system shall separate refund from physical disposition and trace batch recall exposure to known holdings and supplies.

Acceptance AT-INV-08: Refunding a medicine places it in the governed disposition workflow and does not immediately make it sellable.

### SRS INV 09 Reorder policy

ID: SRS-INV-09. Priority: Must. Business: BR 11. Design: 05-Offline-and-Synchronization.md.

The system shall provide location reorder proposals using available, reserved, in transit, and known pending data with freshness shown.

Acceptance AT-INV-09: A branch with stale tills sees an incomplete stock warning instead of a falsely exact reorder quantity.

## Pricing invoices and commercial corrections

### SRS SAL 01 Versioned pricing

ID: SRS-SAL-01. Priority: Must. Business: BR 07. Design: 04-Domain-and-Data.md.

The system shall apply versioned standard, floor, ceiling, and any approved below cost policy to the selected unit and currency.

Acceptance AT-SAL-01: An old offline sale retains its captured policy version after a new price list is activated.

### SRS SAL 02 Actual price

ID: SRS-SAL-02. Priority: Must. Business: BR 07. Design: 04-Domain-and-Data.md.

The system shall persist actual unit price, standard price, discount, tax, and rounding on every posted line.

Acceptance AT-SAL-02: A negotiated sale reconciles using the recorded sold price rather than today's standard price.

### SRS SAL 03 Named approval

ID: SRS-SAL-03. Priority: Must. Business: BR 07. Design: 04-Domain-and-Data.md.

The system shall bind an exceptional price approval to a named actor transaction amount reason and validity.

Acceptance AT-SAL-03: An approval for one line cannot be replayed to discount another invoice and self approval follows policy.

### SRS SAL 04 Transactional checkout

ID: SRS-SAL-04. Priority: Must. Business: BR 06. Design: 04-Domain-and-Data.md.

The system shall commit local sale, supply, allowance, payment, audit, and outbox facts together before reporting success.

Acceptance AT-SAL-04: A simulated storage failure leaves no acknowledged completed sale with missing stock or outbox entries.

### SRS SAL 05 Receipt identity

ID: SRS-SAL-05. Priority: Must. Business: BR 16. Design: 04-Domain-and-Data.md.

The system shall give local receipts collision resistant device and installation references separate from fiscal identifiers.

Acceptance AT-SAL-05: Two offline tills cannot issue the same operational reference and a reprint reuses the original reference.

### SRS SAL 06 Correction history

ID: SRS-SAL-06. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall preserve posted invoices and use linked void return credit or reversal workflows.

Acceptance AT-SAL-06: A user cannot delete a posted sale to conceal its stock or payment effects.

### SRS SAL 07 Cart and stock hold

ID: SRS-SAL-07. Priority: Must. Business: BR 05. Design: 04-Domain-and-Data.md.

The system shall distinguish draft carts, stock reservations, completed supplies, and expired payment holds.

Acceptance AT-SAL-07: A cancelled unpaid cart releases only its own reservation and does not reverse an unrelated completed supply.

## Tender allocation and reconciliation

### SRS PAY 01 Arbitrary split tender

ID: SRS-PAY-01. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall support any permitted combination and repeated instances of cash, M-Pesa STK, M-Pesa C2B, card, and approved credit.

Acceptance AT-PAY-01: One invoice can allocate two verified M-Pesa receipts cash and card without a fixed tender slot limit.

### SRS PAY 02 Cash applied and change

ID: SRS-PAY-02. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall distinguish cash tendered, cash applied, and change returned without treating digital overpayment as cash change.

Acceptance AT-PAY-02: A mixed payment calculates cash change only from the cash tendered and required cash application.

### SRS PAY 03 Payment lifecycle

ID: SRS-PAY-03. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall distinguish collection request acknowledgement, pending result, verified receipt, allocation, reversal, and settlement.

Acceptance AT-PAY-03: A provider request acknowledgement or timeout does not mark an invoice paid.

### SRS PAY 04 Receipt uniqueness

ID: SRS-PAY-04. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall deduplicate provider receipts within merchant provider and environment scope and allocate no more than verified funds.

Acceptance AT-PAY-04: Concurrent tills cannot allocate the same remaining receipt balance twice.

### SRS PAY 05 Offline electronic evidence

ID: SRS-PAY-05. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall keep unverified electronic payment pending or record separately approved exposure instead of confirmed money.

Acceptance AT-PAY-05: Typing an SMS reference offline cannot create a verified M-Pesa receipt or automatically release paid status.

### SRS PAY 06 Late success and reversal

ID: SRS-PAY-06. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall preserve late confirmed funds and reversed receipts with explicit reallocation refund or recovery tasks.

Acceptance AT-PAY-06: A late callback for a cancelled cart creates one unallocated receipt rather than a duplicate sale.

### SRS PAY 07 Card references

ID: SRS-PAY-07. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall record external terminal amount merchant terminal authorization and available batch references without collecting prohibited card secrets.

Acceptance AT-PAY-07: A card entry captures a traceable approval reference while no CVV PIN or full card number is stored.

### SRS PAY 08 Credit control

ID: SRS-PAY-08. Priority: Must. Business: BR 10. Design: 06-Interface-and-Integration.md.

The system shall enforce approved debtor identity limits aging and any centrally assigned offline credit allowance.

Acceptance AT-PAY-08: A disconnected device without assigned credit authority cannot consume a shared live credit limit.

### SRS PAY 09 Refund allocation

ID: SRS-PAY-09. Priority: Must. Business: BR 08. Design: 06-Interface-and-Integration.md.

The system shall link refunds to original sales amounts approvals and destination payment outcomes.

Acceptance AT-PAY-09: A refund request not yet completed remains distinct from a successful transfer of money.

### SRS PAY 10 Shift and settlement

ID: SRS-PAY-10. Priority: Must. Business: BR 11. Design: 06-Interface-and-Integration.md.

The system shall reconcile blind cash declaration electronic receipts provider fees and net bank settlement as separate measures.

Acceptance AT-PAY-10: A provider fee explains a net settlement difference without creating a false cashier cash shortage.

## Accounting tax and finance controls

### SRS FIN 01 Automatic journals

ID: SRS-FIN-01. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall generate balanced idempotent journals from committed operational source occurrences.

Acceptance AT-FIN-01: Replaying a sale event produces one revenue and cost posting per source occurrence with equal debits and credits.

### SRS FIN 02 Cost valuation

ID: SRS-FIN-02. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall use the reviewed valuation scope and method separately from FEFO physical allocation.

Acceptance AT-FIN-02: A transfer within the approved valuation pool carries cost without creating sales revenue.

### SRS FIN 03 Accounting visibility

ID: SRS-FIN-03. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall expose pending, failed, posted, and reconciled accounting effects without hiding incomplete processing.

Acceptance AT-FIN-03: A synchronized sale with failed accounting appears in a recoverable finance exception queue.

### SRS FIN 04 Accounts and periods

ID: SRS-FIN-04. Priority: Must. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall maintain controlled account mappings period locks, correction links, and late offline posting policy.

Acceptance AT-FIN-04: A sale received after period close retains its occurrence date and follows approved accounting date treatment.

### SRS FIN 05 Tax snapshots

ID: SRS-FIN-05. Priority: Must. Business: BR 09. Design: 04-Domain-and-Data.md.

The system shall apply reviewed effective dated tax classifications and rounding retaining the applied snapshot.

Acceptance AT-FIN-05: A rate change does not alter an older posted invoice or silently classify all medicines as exempt.

### SRS FIN 06 Fiscal lifecycle

ID: SRS-FIN-06. Priority: Must. Business: BR 09. Design: 04-Domain-and-Data.md.

The system shall track fiscal submission, acceptance, rejection, uncertain outcome, and correction independently from local sale status.

Acceptance AT-FIN-06: A timed out submission is queried or reconciled before any potentially duplicate issuance.

### SRS FIN 07 Fiscal credit notes

ID: SRS-FIN-07. Priority: Must. Business: BR 09. Design: 04-Domain-and-Data.md.

The system shall link corrections to the original fiscal document and use the approved provider workflow.

Acceptance AT-FIN-07: Returning an item preserves the original fiscal reference and records the accepted correction reference.

### SRS FIN 08 Financial reporting

ID: SRS-FIN-08. Priority: Should. Business: BR 10. Design: 04-Domain-and-Data.md.

The system shall provide trial balance profit and loss balance sheet and supplier or debtor control at the approved feature scope.

Acceptance AT-FIN-08: Reports reconcile to posted journals and identify pending periods devices and processing cutoffs.

## Synchronization and offline durability

### SRS SYN 01 Durable local queue

ID: SRS-SYN-01. Priority: Must. Business: BR 06. Design: 05-Offline-and-Synchronization.md.

The system shall retain unsynchronized committed operations across ordinary app restart and offline reload.

Acceptance AT-SYN-01: After closing and reopening the prepared app the completed sale and pending operation are recoverable.

### SRS SYN 02 Idempotent upload

ID: SRS-SYN-02. Priority: Must. Business: BR 06. Design: 05-Offline-and-Synchronization.md.

The system shall return the durable original result for repeated identical operations and reject changed payload reuse.

Acceptance AT-SYN-02: Ten uploads after a lost acknowledgement create one business effect and one original operation identity.

### SRS SYN 03 Sequence dependencies

ID: SRS-SYN-03. Priority: Must. Business: BR 06. Design: 05-Offline-and-Synchronization.md.

The system shall track installation sequences and preserve dependent ordering without using device timestamps as global order.

Acceptance AT-SYN-03: An uploaded return preceding its sale is held for dependency resolution rather than applied to an unknown invoice.

### SRS SYN 04 Scoped change feed

ID: SRS-SYN-04. Priority: Must. Business: BR 12. Design: 05-Offline-and-Synchronization.md.

The system shall distribute resumable authorized snapshots deltas versions and tombstones.

Acceptance AT-SYN-04: Interrupting a snapshot download cannot leave half a price list active or reveal another branch's patient dataset.

### SRS SYN 05 Foreground synchronization

ID: SRS-SYN-05. Priority: Must. Business: BR 06. Design: 05-Offline-and-Synchronization.md.

The system shall synchronize on launch reconnection and explicit retry without requiring background execution for correctness.

Acceptance AT-SYN-05: A browser that never runs a background task still sends its backlog when reopened online.

### SRS SYN 06 Storage failure

ID: SRS-SYN-06. Priority: Must. Business: BR 13. Design: 05-Offline-and-Synchronization.md.

The system shall detect local quota or storage failures stop unsafe completion and preserve recoverable work.

Acceptance AT-SYN-06: Exhausting the storage quota blocks a new sale before success and leaves prior pending operations readable.

### SRS SYN 07 Client update

ID: SRS-SYN-07. Priority: Must. Business: BR 13. Design: 05-Offline-and-Synchronization.md.

The system shall preserve pending data through supported PWA asset and local schema upgrades and gate incompatible clients.

Acceptance AT-SYN-07: Updating a client with pending sales retains their identifiers content and upload compatibility.

### SRS SYN 08 Conflict workflow

ID: SRS-SYN-08. Priority: Must. Business: BR 17. Design: 05-Offline-and-Synchronization.md.

The system shall preserve completed physical facts and route stock prescription policy and integrity conflicts to responsible review.

Acceptance AT-SYN-08: A clinically conflicting uploaded supply remains traceable and is not silently discarded by last write wins.

### SRS SYN 09 Watermark and recovery

ID: SRS-SYN-09. Priority: Must. Business: BR 13. Design: 05-Offline-and-Synchronization.md.

The system shall fence recovered installations and prevent known consumed grants being reissued after restore.

Acceptance AT-SYN-09: Restoring an old local dataset and reconnecting detects stale authority and blocks new grants until recovery completes.

### SRS SYN 10 Transparent status

ID: SRS-SYN-10. Priority: Must. Business: BR 11. Design: 05-Offline-and-Synchronization.md.

The system shall distinguish locally committed uploaded domain accepted accounting and fiscal status with next actions.

Acceptance AT-SYN-10: Staff can identify a locally completed receipt still awaiting domain or fiscal processing.

## Access privacy and operational controls

### SRS SEC 01 Online authority

ID: SRS-SEC-01. Priority: Must. Business: BR 12. Design: 07-Security-and-Operations.md.

The system shall reevaluate account permissions sessions branch scope and tenant lifecycle on protected cloud operations.

Acceptance AT-SEC-01: Revoking an online permission prevents the next protected action without relying solely on a hidden menu.

### SRS SEC 02 Bounded offline access

ID: SRS-SEC-02. Priority: Must. Business: BR 12. Design: 07-Security-and-Operations.md.

The system shall apply separately defined offline authorization scope expiry and reauthentication rules.

Acceptance AT-SEC-02: An expired offline policy blocks new transactions while retaining previous completed work for upload and recovery.

### SRS SEC 03 Evidence privacy

ID: SRS-SEC-03. Priority: Must. Business: BR 12. Design: 07-Security-and-Operations.md.

The system shall protect patient and prescription files through scoped APIs private storage and applicable scanning.

Acceptance AT-SEC-03: A user lacking patient evidence access cannot fetch the object by guessing its identifier or storage URL.

### SRS SEC 04 Data minimization

ID: SRS-SEC-04. Priority: Must. Business: BR 12. Design: 07-Security-and-Operations.md.

The system shall limit local patient data to justified workflows and separate Unknown from intentionally absent information.

Acceptance AT-SEC-04: A newly enrolled branch till does not download every patient's history across the chain by default.

### SRS SEC 05 Audit and correction

ID: SRS-SEC-05. Priority: Must. Business: BR 12. Design: 07-Security-and-Operations.md.

The system shall record attributable sensitive actions and corrections with actor scope device time reason and source.

Acceptance AT-SEC-05: A stock adjustment or price override can be traced to its named approver and original values.

### SRS SEC 06 Safe telemetry

ID: SRS-SEC-06. Priority: Must. Business: BR 12. Design: 07-Security-and-Operations.md.

The system shall exclude passwords tokens payment credentials unnecessary health content and raw prescription images from telemetry.

Acceptance AT-SEC-06: A provider failure log contains a safe correlation ID without leaking credentials or full clinical payloads.

### SRS SEC 07 Operational queues

ID: SRS-SEC-07. Priority: Must. Business: BR 11. Design: 07-Security-and-Operations.md.

The system shall expose owned aged exceptions for sync stock payment fiscal accounting recall and evidence upload.

Acceptance AT-SEC-07: An unresolved fiscal failure shows age responsible role and a permitted next action.

### SRS SEC 08 Restore and cutover

ID: SRS-SEC-08. Priority: Must. Business: BR 13. Design: 07-Security-and-Operations.md.

The system shall support rehearsed cloud restore and opening data cutover with grants receipts keys and private files reconciled.

Acceptance AT-SEC-08: A restored environment is fenced until already consumed authority and provider references are reconciled.

## Quality targets and release evidence

### SRS NFR 01 Performance target

ID: SRS-NFR-01. Priority: Must. Business: BR 16. Design: 08-Verification-and-Traceability.md. Proposed value: DEC 15.

The proposed target is local product search p95 at most 250 ms and local cash checkout commit p95 at most 500 ms on the agreed Windows reference device excluding printing and human input.

Acceptance AT-NFR-01: Measure at least 1000 operations with 50000 catalog items and report device browser dataset percentile and failure rate.

### SRS NFR 02 Pilot scale target

ID: SRS-NFR-02. Priority: Must. Business: BR 11. Design: 08-Verification-and-Traceability.md. Proposed value: DEC 15.

The proposed cloud acceptance workload is 20 branches 100 enrolled tills and 10 completed sale uploads per second for 15 minutes including retry and backlog traffic.

Acceptance AT-NFR-02: Publish the load profile measured latency backlog recovery and reconciliation totals without treating the proposed scale as a contracted limit.

### SRS NFR 03 Offline capacity target

ID: SRS-NFR-03. Priority: Must. Business: BR 06. Design: 08-Verification-and-Traceability.md. Proposed value: DEC 05.

The owner confirmed a maximum offline window of 12 hours per working shift on 30 November 2026. The proposed capacity target remains at least 10000 queued small sale operations, subject to validated quota, available authority and policy. Confirmed duration is not evidence that checkout or that workload has passed acceptance.

Acceptance AT-NFR-03: Run the defined outage workload and confirm preserved operations local totals and reconciled upload after reconnect.

### SRS NFR 04 Accessibility target

ID: SRS-NFR-04. Priority: Must. Business: BR 16. Design: 08-Verification-and-Traceability.md. Proposed value: DEC 15.

The system shall support keyboard operated checkout visible focus readable errors and the approved accessibility standard with WCAG 2.2 AA proposed.

Acceptance AT-NFR-04: Perform automated checks and manual keyboard and screen reader scenarios on the certified checkout flows.

### SRS NFR 05 Cloud recovery target

ID: SRS-NFR-05. Priority: Must. Business: BR 13. Design: 08-Verification-and-Traceability.md. Proposed value: DEC 11.

The proposed cloud targets are RPO at most 15 minutes and RTO at most 4 hours with independent local unsent loss tolerance explicitly decided.

Acceptance AT-NFR-05: A timed restore rehearsal documents actual loss time key access grant fencing and business reconciliation.

### SRS NFR 06 Availability target

ID: SRS-NFR-06. Priority: Should. Business: BR 13. Design: 08-Verification-and-Traceability.md. Proposed value: DEC 15.

The proposed cloud availability target is 99.9 percent monthly measured separately from customer connectivity provider availability and offline mode.

Acceptance AT-NFR-06: Define measurement windows and exclusions then produce monitoring evidence rather than assuming local mode equals cloud availability.

### SRS NFR 07 Maintainable architecture

ID: SRS-NFR-07. Priority: Must. Business: BR 14. Design: 08-Verification-and-Traceability.md.

The system shall retain Clean Architecture context owned slices repository and unit of work boundaries and the latest stable supported .NET and C# conventions with .NET 10 as the minimum and a reviewed template compatibility plan.

Acceptance AT-NFR-07: Architecture checks catch prohibited UI persistence and cross context repository access and builds use the approved supported SDK.

### SRS NFR 08 Query and locking discipline

ID: SRS-NFR-08. Priority: Must. Business: BR 05. Design: 08-Verification-and-Traceability.md.

The system shall bound projections paging and queries avoid N plus one loading and prevent inconsistent stock lock ordering.

Acceptance AT-NFR-08: Profile checkout and branch reports and run concurrent last stock and grant allocation scenarios with bounded conflict retries.

### SRS NFR 09 Version compatibility

ID: SRS-NFR-09. Priority: Must. Business: BR 13. Design: 08-Verification-and-Traceability.md.

The system shall publish a tested client protocol local schema and server compatibility matrix with an explicit upgrade window.

Acceptance AT-NFR-09: A supported older client can upload pending work and an unsupported client receives an actionable safe restriction.

### SRS NFR 10 Acceptance provenance

ID: SRS-NFR-10. Priority: Must. Business: BR 17. Design: 08-Verification-and-Traceability.md.

The system release record shall distinguish simulated sandbox live provider browser hardware deployed and recovery verification.

Acceptance AT-NFR-10: The sign off checklist links actual evidence for each shipped capability and identifies all unperformed checks.

## Release and scope exclusions

These requirements do not establish a legal entitlement to diagnose prescribe substitute or dispense. The validated professional policy governs enabled actions. No interaction engine tax treatment provider callback authentication or offline fiscal behavior is assumed complete from a generic abstraction.

Later scope includes native mobile customer ordering delivery apps insurance adjudication SHA HMIS clinical modules and direct LlanHealth integration implementation. The system preserves extension boundaries without creating unused hospital workflows. Advanced wholesale and full accounting feature depth must be resolved in scope before implementation.

## Changes and acceptance

Requirement IDs remain stable across revisions. Superseded records retain replacement links. Changes affecting clinical scope stock authority tax financial treatment privacy or recovery update their design and acceptance evidence together. The 08 Verification and Traceability document maps every requirement to its business outcome design and test.
