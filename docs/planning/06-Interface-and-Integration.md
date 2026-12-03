# LlanPharm Interface and Integration Specification

Version 0.1 | 29 November 2026 | Status Proposed contracts | Document IIS

## Purpose and contract principles

This document separates internal API behavior from provider and hardware acceptance. Route names are proposed. Each command has a stable request identifier tenant and branch authority resolved on the server a versioned payload and an explicit outcome. Use provider neutral application contracts and isolate wire DTOs credentials error codes and retries inside the owning provider adapter.

Use HTTPS JSON decimal amounts expressed without binary floating point ambiguity currency identifiers pagination cancellation and bounded request sizes. Expected business outcomes use the template AppResponse and problem details conventions. Do not expose stack traces secrets or provider raw errors. Context operations are asynchronous and idempotent where they can create monetary stock fiscal or professional effects.

## Internal operation families

| Family | Illustrative route | Required behavior |
| --- | --- | --- |
| Device enrollment | POST /api/v1/tills/enroll | Online approval issue one enrollment and scoped bootstrap |
| Stock grant | POST /api/v1/tills/stock-grants | Allocate under central stock concurrency control |
| Grant surrender | POST /api/v1/tills/stock-grants/surrender | Close source authority before reallocation |
| Operation upload | POST /api/v1/sync/operations | Durable inbox deduplication and separate processing outcome |
| Operation status | GET /api/v1/sync/operations/{id} | Resolve a lost acknowledgement safely |
| Change feed | GET /api/v1/sync/changes | Scoped opaque cursor explicit versions and tombstones |
| Prescription review | POST /api/v1/prescriptions/{id}/reviews | Validate professional scope capture evidence |
| Receipt allocation | POST /api/v1/payment-receipts/{id}/allocations | Consume verified allocatable balance once |
| Fiscal status | GET /api/v1/fiscal-documents/{id} | Distinguish queued accepted rejected and correction state |
| Transfer receipt | POST /api/v1/transfers/{id}/receipts | Record actual receipt and unresolved differences |

An HTTP success for inbox persistence is not a claim of domain or fiscal acceptance. Include a processing status stable code safe user message correlation ID and durable result reference. Define limits and the version compatibility matrix before publishing OpenAPI.

## M Pesa integration

Daraja is the official Safaricom integration entry point [SRC 10]. Final endpoints payload versions permissions merchant products and operational requirements must be verified against the selected merchant account and current provider documentation. This pack does not assert that every Till and Paybill setup exposes identical callback capabilities.

Store merchant configurations per tenant legal entity branch or shared collection arrangement. Credentials remain server side in approved secret storage. Map callbacks through known merchant registration and request correlation; never let an untrusted tenant field select financial ownership.

The adapter exposes StartCollection GetCollectionOutcome IngestReceipt AllocateReceipt RequestRefund and ReconcileSettlement contracts where the selected provider arrangement supports them. Request acknowledgement remains Pending until verified payment outcome. A provider callback is processed idempotently with integrity and correlation checks appropriate to the provider. Do not assume every provider signs callbacks; verify available authentication and authoritative query capabilities.

Test duplicate delayed missing and out of order notifications unexpected merchant amount currency phone mismatch reversals timeouts and status queries. Late successful collection creates a verified unallocated receipt if the original sale has already been cancelled. Reallocation and refund require explicit authority.

An offline till cannot prove payment from a screenshot SMS or typed code alone. Propose cloud confirmed electronic funds or centrally assigned verified funds only. Any exceptional supply without confirmed money is recorded as approved exposure with a named responsible actor rather than fabricated successful M-Pesa.

## Card and PDQ integration

Initial support can record payments authorized by an external terminal including amount, currency, acquirer, merchant, terminal, approval reference RRN where available and settlement batch. This is different from a bidirectional terminal integration. Choose the pilot acquirer hardware and interface before describing terminal authorization as automated.

Never collect full card numbers CVV or PIN in LlanPharm. Retain only necessary masked references. Provider and acquirer review establishes payment security scope. Split payments permit several card or M-Pesa receipts on one invoice. Refunds record their destination and outcome rather than subtracting an arbitrary tender line.

## Fiscal integration

KRA distinguishes OSCU and VSCU and describes testing and certification for direct or third party integration [SRC 08]. Choose a certified intermediary or an appropriate direct certification route. A local outbox is not evidence that LlanPharm implements VSCU.

Map fiscal registration legal entity branch device and invoice sequence explicitly. Application receipt references and fiscal identifiers are separate. Adapter operations submit retrieve status correct and reconcile documents under the selected provider's approved contract.

The interface must define buyer details item classification pack conversion tax rounding totals invoice identity timestamps credit note original reference and retry behavior. Prevent duplicate fiscal issuance after a timeout through provider supported correlation and status lookup. Uncertain issuance becomes an exception rather than an automatic new invoice.

Use effective dated reviewed item tax classification. Do not infer tax treatment solely from medicine supplement or cosmetic category. Capture the applied classification and rate on invoice lines. Tax recoverability returns discounts and outage receipt wording need tax owner and provider validation. No universal offline fiscal signing behavior is assumed.

## Terminology and catalog interfaces

WHO's API provides versioned ICD content; use official identifiers and release selection rather than a hard coded unversioned lookup [SRC 06]. Diagnoses retain the selected system and release. Do not automatically translate between ICD revisions using a supposed one to one match [SRC 07].

PPB provides product verification registers [SRC 09]. Bulk acquisition redistribution caching and updates require confirmed rights and a documented process. A verified catalog import has provenance duplicate checks rejected rows and an explicit publication approval. Interaction knowledge is a separate licensed or otherwise authorized source. No comprehensive clinical decision support is implied by PPB registration or ICD lookup.

## Hardware and human interfaces

Initial certification covers selected Windows versions browsers barcode modes receipt printers and label printers. A keyboard wedge barcode scanner can be evaluated before adding specialized drivers. Browser printing may require a print dialog; unattended thermal printing needs an explicit validated mechanism and any approved local agent.

Test scanner focus repeated scans pack versus unit barcodes receipt width page scaling label text long names batch expiry printer unavailable paper exhaustion and reprint after a crash. Do not promise plug and play across all printers. Keep a human readable product search and printing fallback.

Prescriber or supplier attachments use permission protected upload download scanning and retention. They must not become public object URLs. A locally captured attachment can remain Pending upload without concealing the transaction's evidence status.

## Future interfaces

Customer ordering is Later scope. A future order requests stock reservation prescription review picking and delivery handover rather than immediately recording supply. LlanHealth integration will exchange tenant mapped patient references prescriptions dispensing statuses and invoices through explicit contracts. It will not directly share LlanPharm tables or bypass pharmacy authorization.
