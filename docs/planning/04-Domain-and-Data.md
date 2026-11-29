# LlanPharm Domain and Data Specification

Version 0.1 | 29 November 2026 | Status Proposed design | Document DDS

## Purpose and ownership

This document defines the logical records invariants and state transitions needed by the SRS. It is not a final SQL schema. Aggregate size indexes provider types and migration order will be refined during implementation. Every business record has an owning context. Cross context references are stable identifiers rather than unrestricted entity navigation.

## Organization and device records

| Record | Essential fields | Invariant |
| --- | --- | --- |
| Tenant reference | TenantId status deployment stamp | Resolved through the retained platform |
| Legal entity | TenantId LegalEntityId name fiscal registration base currency | Fiscal ownership is explicit |
| Branch | TenantId BranchId LegalEntityId name timezone active status | Branch belongs to the current tenant |
| Stock location | TenantId BranchId LocationId type eligibility | Physical custody differs from selling authority |
| Till enrollment | DeviceId installation epoch tenant branch status registered actor | One active enrollment per local operational dataset |
| Offline authorization | policy version named subject scope allowed actions validity signature | No greater authority than assigned central permissions |
| Shift | device branch actor opened closed declared totals status | Local close retains pending sync status |

Tenant and branch keys participate in foreign keys indexes uniqueness and conditional writes where applicable. A supplied tenant ID is never sufficient write authority. Platform global catalog references and central registry records have explicit separate scope; not every table is tenant owned.

## Catalog model

Ingredient identifies a substance independently of brand. ClinicalFormulation combines one or more component strengths dosage form route and release characteristics. FormulationComponent stores a numeric strength numerator unit denominator quantity unit and ingredient relationship. Product identifies the commercial medicine or non medicine item manufacturer and registration references. Pack identifies packaging size barcode and permitted purchasing and dispensing conversions.

TenantProductPolicy holds local prices reorder parameters restrictions and supplier preferences. CatalogSourceVersion holds provenance permitted use verification and publication state. Registration status and clinical equivalence are different concepts. A registration or source update never rewrites an old receipt's product description.

Use a category system that permits medicines devices consumables cosmetics and other retail items without assigning medicine only attributes to every product. Therapeutic ATC classification can have a governed relationship to formulations; it is not the generic ingredient identity.

Pack conversions are versioned rational or exact decimal relationships within compatible dimensions. A purchase of two packs containing one hundred tablets each yields two hundred tablet units. Dose units and stock units are not interchangeable. Container dispensing and opened container policy are distinct from fractional strip policy.

## Patient and prescription records

PatientReference holds tenant scoped identifiers names required demographics contacts and merge history. Anonymous OTC buyers are supported where the workflow permits. Allergies include substance reaction verification source and Unknown versus None known status.

Prescription records source, prescriber identifiers, date, validity, patient reference, evidence objects, and review state. PrescriptionLine records formulation request optional selected commercial product regimen and prescribed quantity. RegimenSegment records dose unit route timing interval calendar schedule duration bounds PRN indication and maximum where applicable.

PrescriptionFulfillmentGrant assigns scarce remaining supply authority to one enrollment or an online coordinated workflow. DispensingEvent links the prescription line verification actor product batch quantity label instruction snapshot and completion time. Return of money does not automatically replenish clinical fulfillment rights. A correction requires a professional decision and linked history.

DiagnosisCoding records system release code or expression display source author and asserted certainty. Store a prescriber documented diagnosis separately from a patient reported concern. ICD codes describe conditions; they do not independently grant authority to diagnose.

## Procurement and custody records

PurchaseOrder and lines express requested quantities and agreed economics. GoodsReceipt and lines express actual delivered accepted rejected and quarantined quantities by pack and batch. SupplierInvoice records amounts and tax evidence separately from receipt timing. Match records connect ordered received and invoiced quantities. Free goods are identified explicitly and enter the chosen unit cost calculation.

Transfer stores source destination requested quantity and approvals. TransferIssue records source batches released to transit. TransferReceipt records destination accepted short damaged and rejected quantities. Exception resolution preserves source issue and actual receipt. A transfer cannot manufacture availability at both ends.

Batch identity uses product and supplier or manufacturer lot information with expiry and any relevant retest or opened container date. StockHolding represents quantity in a custody status. MovementLedger entries record immutable quantity change source document location batch actor timestamps and reversal relationship. ProjectionBalance and its version can be updated transactionally and rebuilt.

## Stock conservation and authority

Physical system quantity equals opening quantity plus accepted receipts plus received transfers plus permitted returns and positive adjustments minus supplies issued transfers supplier returns write offs and negative adjustments. Transfers inside the same legal entity change location rather than chain total.

For eligible quantity Q, centrally unallocated authority U and outstanding device grants G, maintain U plus sum G no greater than Q after accounting for other reservations and blocked stock. Local consumption converts granted authority into a sale without making its quantity available centrally. At synchronization the central stock movement and grant consumption reconcile together so the same quantity is not subtracted twice.

Store initial grant quantity cumulative accepted consumption confirmed returned quantity and unresolved quantity. Partial synchronization uses monotonically increasing confirmed operation effects. An expired authorization stops future use but does not prove the device has unused stock rights.

## Sales and payment records

Invoice records tenant legal entity branch device installation sequence customer currency commercial status and fiscal linkage. InvoiceLine stores product, pack, quantity, unit, standard price, actual price, discount, tax classification, rate, calculated tax, and cost snapshot reference. Posted line facts are immutable.

PaymentAttempt is a request to collect funds. MoneyReceipt is evidence of money received or authorized with provider merchant currency amount and reference. PaymentAllocation applies a receipt balance to an invoice. Refund is a distinct instructed authorized and completed workflow. Settlement records gross receipt, fees, deductions, net amount, and bank date. CreditAllocation creates receivable exposure and consumes a credit limit.

The uniqueness key for a provider receipt includes provider merchant identity environment and transaction reference rather than assuming all receipt codes are globally unique. Allocation cannot exceed confirmed available funds and cannot make a receipt negative. Cash tendered cash applied and change returned are distinct values.

## Accounting model

Propose moving weighted average cost by tenant legal entity and product in base units. Interbranch transfers within that valuation pool carry cost without generating revenue. Cross legal entity transfers require separate accounting rules before enablement. This costing scope is a proposal under DEC 06.

Illustrative postings below explain direction and do not establish statutory treatment or tax recoverability.

| Event | Debit | Credit |
| --- | --- | --- |
| Accepted goods before supplier invoice | Inventory | Goods received not invoiced |
| Matched supplier invoice | Goods received not invoiced and eligible input tax | Supplier payable |
| Supplier payment | Supplier payable | Cash or bank clearing |
| Sale | Cash or provider clearing and receivable as allocated | Net sales and output tax where applicable |
| Supply cost | Cost of goods sold | Inventory at the applied valuation |
| Provider settlement | Bank and transaction fee expense | Provider clearing |
| Approved expiry or loss | Appropriate stock loss expense | Inventory |
| Customer deposit | Cash or provider clearing | Customer deposit liability |

A purchase paid immediately still has traceable receipt invoice and payment facts. Inventory and cost posting depend on recoverable tax freight rebates and free quantity policy. Discount presentation as net revenue or a contra account must be chosen consistently.

Journal has a unique source occurrence currency accounting date status and lines. Debits equal credits for the posting currency. Posted journals are reversed with linked entries rather than edited. Period locks control backdating and late offline arrivals. Preserve event time received time accounting date and policy version separately.

## State transitions

| Aggregate | Main states | Controlled transitions |
| --- | --- | --- |
| Prescription | Draft reviewed active partially supplied fulfilled expired cancelled | Verification and fulfillment rights govern supply |
| Sale | Draft locally committed sync pending accepted needs review corrected | Physical completion is preserved |
| Payment attempt | Created pending succeeded failed timed out | A timeout can later receive verified success |
| Money receipt | Verified partly allocated fully allocated reversed | Reversal creates a recovery obligation |
| Transfer | Requested approved partly issued in transit partly received received exception closed | Quantity conservation governs closure |
| Fiscal document | Pending queued submitted accepted rejected correction pending corrected | Provider identity and original reference persist |
| Grant | Issued partly consumed exhausted return pending closed recovery blocked | Closure requires evidence of all consumption or fencing |
| Device | Enrolled active suspended retiring recovery blocked retired | Replacement uses a new installation epoch |

## Data handling and retention

Use explicit retention classes for prescriptions financial documents security logs KYC and local operational data. Do not apply general business KYC defaults to patient records. Define legal holds and correction history. Remove local sensitive data only after its operational need and retention policy permit; never purge unacknowledged sales as a logout side effect.

Amounts use decimal arithmetic and a currency. Quantity precision is per unit. Store UTC instants and relevant local business dates with branch timezone. Index tenant, branch, and device sequence source occurrence merchant reference location product batch and status as required by measured query plans. Final physical schema and retention durations remain design decisions requiring review.
