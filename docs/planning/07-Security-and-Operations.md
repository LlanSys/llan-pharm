# LlanPharm Security and Operations Specification

Version 0.1 | 29 November 2026 | Status Proposed controls | Document SOS

## Purpose and responsibility

Security covers tenant isolation health data offline devices professional authority payments and operational recovery. This is a control specification rather than a completed security assessment or legal certification. The pilot needs named platform branch clinical finance privacy and recovery owners.

## Identity and authorization

Retain StarterTemplate account admission sessions MFA tenant resolution and permission grants. Separate platform operator chain administrator branch manager pharmacist dispenser cashier storekeeper and accountant capabilities. Role labels do not grant authority. Every protected cloud operation checks active account effective permissions tenant branch scope and relevant module entitlement.

User supplied tenant or branch IDs never override signed identity and persisted ownership. Apply explicit tenant predicates in bulk operations and include tenant scope in cache keys object access exports jobs inbox and outbox records. Cross branch access within a tenant also needs explicit authorization.

Named approvals include actor target operation amount or quantity reason time and expiry. Proposed separation prevents self approval of below cost sales stock loss significant refunds and restricted supply except through documented emergency policy. Tenant owners do not automatically gain clinical authority.

## Offline access

Use a separate bounded offline authorization design rather than accepting an expired API JWT as local permission. Initial user setup and device enrollment require online verification. Decide local unlock and any offline user change mechanism through a threat review. Never store cloud passwords or central provider credentials in the PWA.

Propose a maximum twelve hour offline work window with shorter limits for higher risk actions. Actual values and restrictions remain DEC 04 and DEC 05. Local permissions cannot outlive the downloaded policy. On reconnection obtain revocations before granting new rights. Historical completed operations retain their evidence even if the user is now inactive.

A disconnected device cannot know an immediate cloud suspension or recall. Publish that residual limitation. Device time can be altered; use recorded server contact and available monotonic signals to detect obvious rollback and require reconnect when trust is lost. Browser mechanisms are not equivalent to hardware trusted time.

## Data protection

Collect only fields justified by the workflow. Apply a processing basis privacy notices controller processor responsibilities and data subject procedures appropriate to health information. The privacy owner must assess registration impact assessment cross border hosting children and retention requirements against applicable guidance [SRC 11]. Do not invent a mandatory consent requirement for every processing activity.

Separate patient care information prescription evidence financial data KYC and security logs. Approve retention schedules for each class. Encrypt transport backups and private storage with managed key access. Local encryption key custody and unattended device behavior require a verified design; do not imply that client encryption protects an unlocked compromised session.

Use managed Windows accounts screen locks endpoint protection encrypted disks where organizational policy permits and restricted browser profiles. Avoid public shared profiles. Local installation cloning manual site data clearing and recovery must be governed. Data minimization reduces the consequences of a stolen device.

## Audit and support

Append attributable records for professional review supply price policy changes approvals stock adjustments refunds grant lifecycle enrollments support access exports and recovery. Include source operation device branch actor occurred and received time correlation policy version and correction relationship. Protect audit storage and retention without claiming it is tamper proof.

Logs exclude prescription images full patient histories access tokens secrets and payment credentials. Limit sensitive references and redact provider payloads. Support access is time bounded tenant approved scoped and audited through retained platform patterns. Platform staff do not receive routine health record browsing rights.

## Operations and observability

Monitor API and worker health local pending operation age sequence gaps allowance reconciliation inbox backlog outbox backlog fiscal failures unsettled provider receipts accounting imbalance recalls stale clients and storage failures. Dashboards identify owner severity age source and next action. Notifications do not contain unnecessary patient information.

Structured logs and metrics use tenant safe correlation identifiers. Distinguish provider outage from application failure. The branch view shows last device contact and pending state. Cloud availability is not evidence that every till has synchronized.

## Backup recovery and continuity

Back up the cloud database private evidence configuration and required key access. Rehearse restoration including pending workflows accounting idempotency provider references and audit continuity. Prevent restored cloud data from reissuing grants or reprocessing receipts already consumed after the backup. Preserve independent watermarks or use a fenced recovery and reconciliation plan before restarting writes.

Local unuploaded sales are outside cloud backups. Define local data loss tolerance and approved encrypted recovery export before the pilot. An export is not safe to restore into two independent spenders. Fence the old enrollment require online recovery and reconcile stock and prescription balances.

A manual continuity process records outage sales supply evidence provisional references and later reconciliation if the application cannot operate. It must not silently authorize electronic payments or restricted supply. Pharmacist tax and operations owners must review this process.

## Proposed service targets

| Measure | Proposed target | Boundary |
| --- | --- | --- |
| Cloud service availability | 99.9 percent per calendar month | Measure separately from customer internet and provider availability |
| Cloud recovery point | At most 15 minutes | Requires suitable backup and log strategy |
| Cloud recovery time | At most 4 hours | Measured in a full rehearsal |
| Local committed sale after ordinary restart | No lost acknowledged local transaction | Excludes disk loss profile deletion and unproven privileged rollback |
| Offline operating window | Up to 12 hours | Subject to policy data and assigned authority |
| Unsynchronized device disaster loss | To be decided before pilot | Cloud backup cannot recover never uploaded work |

These are proposed engineering targets pending cost infrastructure and pilot agreement. They are not achieved service commitments.

## Incident and release procedures

Classify cross tenant exposure duplicate supply lost local work payment misallocation fiscal duplicate and unauthorized device use as incidents requiring containment evidence preservation and owner notification. Restrict affected authority without deleting completed transactions. Reconcile stock and cash before reopening devices.

Release readiness requires unit integration browser device failure recovery and professional acceptance evidence. Record separate results for simulated providers sandbox providers live provider credentials tested hardware deployed cloud and restored systems. No release may claim an unperformed category.
