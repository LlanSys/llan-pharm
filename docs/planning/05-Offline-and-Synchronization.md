# LlanPharm Offline and Synchronization Specification

Version 0.1 | 29 November 2026 | Status Proposed design | Document OSD

## Purpose and operating contract

Each enrolled till can open its prepared PWA and complete permitted work without cloud or LAN connectivity. Offline operation is bounded by downloaded data available authority authorization lifetime and durable local storage. Initial enrollment first user setup new provider confirmation and central policy changes require connectivity.

The default proposal permits local cash sales and verified prescription supplies within assigned stock and fulfillment rights. Credit shared electronic payment balance customer return to sellable stock interbranch authority reallocation and restricted medicine policies require separate review. Offline mode must not mean that every cloud operation is available.

## Device lifecycle and local ownership

Enrollment requires an authenticated authorized online operator. The cloud assigns tenant, branch, and device ID installation epoch and supported schema version and records user and physical till information. The device downloads a signed policy package scoped catalog stock grants and only operationally necessary patient or prescription records.

Propose one active sale writer per enrollment. A cross tab lock can coordinate normal browser sessions but is not a security boundary against an administrator cloning browser data. Block extra active writers and display a useful recovery action. Each browser profile installation or replacement gets its own enrollment. Operating system profile copying is not a supported provisioning method.

A till must identify online disconnected synchronizing degraded storage policy expired and recovery blocked states. Last successful contact pending operation count oldest pending age available storage and policy expiry are visible to authorized staff. A cloud report cannot label an unreachable till synchronized.

## Offline authority

The owner confirmed a maximum offline window of 12 hours per working shift on 30 November 2026. A working window has a fixed deadline established online; additional stock allocations do not extend it. A shorter window may be used. Staff/professional authorization, freshness and workflow restrictions remain separate gates. See [signed allocation implementation](../development/signed-stock-allocations.md) for the delivered scope and verification.

Stock grants are scoped to tenant, branch, location, product, batch, device, and installation epoch. Each grant includes ID quantity version issued time relevant restrictions and central signature or equivalent integrity proof. A signature proves issuer and content integrity; it cannot make a compromised client honest or prevent offline replay of a copied local database.

Central allocation serializes against all stock consumers. Local transactions consume only their own remaining allowance. FEFO operates among eligible batches in the till's verified grant manifest. The inventory use screen verifies the exact preview at commitment, and a signed recall notice survives restart. [Batch recall and stock selection](../development/batch-recall-and-fefo.md).

To reallocate allowance the originating till first freezes use records remaining quantity uploads all prior consumption and requests surrender. The server confirms the last accepted sequence and closes the grant before returning unused authority to the pool. If the acknowledgement is lost the originating till remains frozen until it obtains the durable outcome. A grant must not become spendable again from an old local snapshot.

Grant expiry stops new transactions after its validity rule; it does not automatically return unknown unused quantity. Lost devices require fencing recovery evidence and stock reconciliation. A maximum grant validity is useful for authorization but does not solve conservation by itself.

Prescriptions and reusable payment funds require exclusive allocations when used offline. Propose online only allocation of shared M-Pesa balances and credit until an equivalent authority protocol is proven. Restrict a prescription line to an assigned till fulfillment grant or require online coordination. A newly transcribed paper prescription can be recorded offline but cross branch duplicate detection is unavailable; professional policy must define permitted supply and evidence.

## Local checkout transaction

Before commit the client validates enrollment local actor policy validity item status known recalls expiry pricing prescriptions payment evidence and remaining assigned authority. It calculates amounts deterministically from captured policy versions.

One local transaction writes the invoice lines actual prices tax snapshots dispensing facts batch and allowance consumption payment application cash change approval evidence shift attribution audit and outbox envelope. If any part fails the sale remains incomplete and no success receipt is issued.

After durable storage completes the client shows the local receipt reference and queues printing. A printer failure offers reprint of the same transaction. A crash after commit but before confirmation is recovered by searching the operation ID or local receipt rather than creating another sale. Users can distinguish locally completed work from a cloud accepted or fiscal accepted document.

Financial postings in the cloud may follow synchronization. A local sales summary can be produced from local facts but must not assert that consolidated accounts are current.

## Operation envelope

| Field | Contract |
| --- | --- |
| OperationId | Stable opaque identifier created once and reused on every retry |
| Tenant Branch Device Installation | Claimed scope checked against authenticated enrollment and grant ownership |
| Sequence | Monotonic per installation sequence allocated with the local commit |
| OperationType and SchemaVersion | Versioned business operation rather than raw database mutation |
| OccurredAt and LocalBusinessDate | Device evidence with timezone and clock status |
| PolicyVersions | Pricing tax catalog authorization and clinical rule versions used |
| AuthorityReferences | Stock prescription and approved funds or credit references |
| Payload and PayloadHash | Immutable completed business facts and a canonical integrity hash |
| Correlation and Causation | Links to original transaction return transfer or provider attempt |
| ReceivedAt and ProcessingStatus | Server assigned evidence returned in the acknowledgement |

Device IDs or tenant fields supplied in JSON do not confer authority. Access tokens identify the enrollment during transport. Persisted offline operations additionally carry proof of the bounded authority at the time of local work. The server distinguishes expired upload credentials from the historical evidence for a completed sale.

A proposed upload route is POST /api/v1/sync/operations. A status route returns durable outcomes by operation ID. A change feed returns authorized scoped projections after an opaque cursor. These are design contracts rather than implemented endpoints.

## Server ingestion and processing

Authenticate the current transport principal verify enrollment limits and parse bounded payloads. Use a unique tenant device epoch operation key. The same ID with the same canonical payload returns the existing result. The same ID with different content creates an integrity exception and never replaces the original.

Persist an inbox envelope before acknowledging durable receipt. Domain acceptance is a separate explicit status if processing is asynchronous. Buffer sequence gaps within a bounded policy; do not apply a dependent sale correction before its original. Different devices have no global timestamp order. Preserve original sequence and server acceptance time.

Consume the matching scarce authority in the same domain transaction as the accepted facts or through the persisted coordinator described in the ISD. Persist effects outbox and domain acknowledgement together where applicable. Return Accepted PendingDependency NeedsReview or RejectedEnvelope with stable codes and safe messages. A technical rejection must leave completed local evidence recoverable.

Retry transient failures with bounded exponential backoff and jitter. Do not classify provider or domain rejection as a retryable transport failure. Backpressure must prevent an old backlog from exhausting memory or starving current work. Upload metadata before large attachments and preserve attachment pending state.

## Pulling changes and updates

The client obtains versioned deltas catalog snapshots policy changes recalls user restrictions and explicit tombstones through a scoped cursor. The cursor does not authorize a new tenant or branch. A snapshot swap must be atomic or resumable; never show half an imported price list as current.

Keep transaction snapshots even when catalog descriptions or rates change. New centrally published rules affect future local work only after receipt and activation. Emergency recall policies can require a recent feed or block classes of supply when stale. No disconnected client can guarantee instant adoption.

Version both protocol and local schema. Proposed server support covers the current and immediately previous client protocol during a documented upgrade window. Choose actual versions and grace duration before release. A service worker update must not reload a till during local checkout or delete old pending envelopes. Require a safe update point and migrate the local database transactionally.

Synchronization runs in the foreground on launch reconnect and bounded intervals and has a manual retry. Browser background execution is an optimization rather than a correctness dependency. Closing the browser can pause progress; the UI must not imply uploads will necessarily continue.

## Conflict policy

| Conflict | Required treatment |
| --- | --- |
| Duplicate envelope and identical payload | Return original durable result without new effects |
| Reused ID with changed payload | Retain original record flag integrity incident |
| Device sequence gap | Hold dependent work request missing sequence |
| Insufficient or mismatched allowance | Preserve completed evidence block new work on affected authority investigate |
| Price or tax policy changed after local capture | Retain captured facts apply reviewed historical policy and route exceptions |
| Recall received after physical supply | Trace exposure notify authorized staff preserve supply history |
| Prescription already fulfilled elsewhere | Preserve evidence flag clinical exception do not silently merge balances |
| Late verified payment after cancellation | Create unallocated receipt and refund or allocation task |
| Accounting period already locked | Post under approved late arrival policy with original event date preserved |
| Same person created offline twice | Reconcile patient identity with audit history without deleting transactions |

Last write wins is prohibited for stock money prescriptions posted journals and professional review. Editable low risk notes may use optimistic conflict resolution with actor review.

## Recovery and physical limits

Retain pending work until durable acknowledgement and any required evidence retention. Before logout user change reset decommission or storage maintenance inspect pending work. A lost device may contain the only copy of an offline sale. Cloud backup cannot recover a record never uploaded. Document the residual loss window and any approved encrypted local export process.

Browser rollback after reconnect must trigger a server watermark or epoch mismatch. While fully offline a restored stale browser profile can replay local authority undetectably; mitigate with managed device controls bounded authority and audited recovery. Do not claim tamper proof storage or cryptographic prevention of every privileged device attack.

An export must be encrypted access controlled versioned and bound to its original enrollment. Import cannot create a second active spender. It requires an online recovery procedure that fences the old installation and reconciles unknown consumption.

## Proof requirements

The first prototype must show crash recovery duplicate replay missing acknowledgements multiple tabs storage exhaustion policy expiry grant surrender lost device recovery and old client upgrades. Include a test that restores an old local dataset. Explicitly document which protections act only after reconnection.

The owner confirmed the maximum outage allowance as twelve hours per working shift on 30 November 2026. Hardware, capacity and workflow acceptance remain pending pilot review. It is a product policy target rather than a promise that all tenders recalls or clinical functions remain available for that period. Other values in the SRS are provisional.

## Implemented unused-budget path — 30 November 2026

[Milestone 5](../development/unused-stock-budget-returns.md) implements durable freeze and signed acknowledgement recovery for the current never-consumable stock-budget policy. The whole window's allocation IDs are hashed into a bounded manifest. The enrolled installation signs a fresh window-scoped proof only after an IndexedDB transaction verifies empty local prototype journals and persists the freeze. An MFA-authorized stock manager completes the return under the tenant transaction lock. Only the retained same-window return marker releases reservations; expiry and revocation do not.

The source stays frozen through a missing reply, reload and offline restart. Existing read-only delivery supplies a signed retained receipt on reconnect, and its local marker dominates older issued pages. Preparation and receipt acquisition do not enable checkout. Partial consumption, final sequence reconciliation, restored profiles and lost/revoked installations require the future consumption/recovery protocols; they cannot use this unused-budget return.

## Implemented inventory-consumption path — 1 December 2026

[Milestone 6](../development/offline-staff-and-consumption.md) adds a separate purpose/policy for technical stock consumption. A currently authenticated human with MFA and stock.consume authorizes their own prepared key after branch assignment. The fixed maximum remains twelve hours; local unlock lasts at most five minutes. An atomic local transaction preserves the signed quantity entry, reduced grant allowance, sequence/hash and outbox. Upload validates historical staff and stock authority; exact replay has no further physical effect. Foreground reconnect requests are queued when another operation is finishing.

Settlement uses current installation proof, a complete signed-grant manifest and the exact server-accepted final sequence/hash. Only the retained signed settlement marker releases the remaining holds. Lost responses remain frozen and recover through signed inspection. Expiry/revocation alone never releases reservations. These facts do not complete clinical supply, sales/finance, lost-device recovery, privileged profile rollback or cloud-restore acceptance. Existing budget-only windows cannot use this protocol. Final local evidence is maintained in the milestone record.
