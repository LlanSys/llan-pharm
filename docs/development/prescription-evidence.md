# Private prescription evidence

M8.2 attachment workflow for the Kenya rehearsal. Open the right prescription intake draft in Clinical Intake, upload a source file, then run its safety check. The upload is durably retained as Pending before a check can start. The attachment list shows the recorded status after refresh. The approved source classification and professional review remain distinct steps. [Clinical intake workflow](clinical-intake.md) · [Kenya rehearsal profile](professional-branch-authority.md#kenya-pilot-rehearsal-profile).

## Access and limits

Grant the evidence role each of clinical.view, clinical.intake and clinical.evidence through existing IAM delegation. A current MFA session, active human and Professional duty at the owning branch are required for listing, uploading, checking and downloading. A draft and attachment ID must agree with their tenant and branch. The new permission is registered without modifying role templates. The control plane, support users and offline tills have no separate access path to these files.

The rehearsal limit is 2 MiB per PDF, JPEG or PNG and eight retained files on a draft. A short signature identifies the expected format before storage. The scan and later professional review provide separate assurance. Display uses generated labels and filenames, which keeps original filename metadata out of the database and response. Files can contain identifying information. Use fictional files for rehearsals.

## Storage and checking

The Operations transaction stores encrypted bytes and metadata atomically. PostgreSQL keeps patient evidence in the owning tenant data plane. Data Protection authenticates ciphertext against purpose, tenant and evidence ID. Routine status reads project metadata without reading the encrypted bytes. No new blob account or client URL is required. An actual rollout needs assessed storage volume, approved retention and reliable recovery of both database and Data Protection keys.

Upload retries keep the same operation ID, scoped to the actor, draft and checksum. An authorized check first reserves a two-minute lease. The scanner receives plaintext only after successful decryption and checksum verification. The scan runs outside the database transaction. A result can finalize only the current lease under a new scoped transaction. Unavailable checks allow a retry after 30 seconds. An abandoned lease is retryable after expiry. Clean and Blocked are terminal in this workflow. A replacement is another retained attachment.

Downloading requires a clean result, valid encrypted bytes, matching length, format and SHA-256, and current access. The response is a no-store attachment with a generic filename. Clinical request bodies and multipart content are excluded from debug body logs. No public or signed download URL is issued.

## Configure the clinical scanner

The ClamAV protocol implementation is shared with KYC. The clinical client has separate PrescriptionEvidence configuration and uses an explicit ScannerEnabled setting. The default is disabled and returns RetryRequired without contacting a scanner. Configure a trusted private endpoint for a disposable synthetic rehearsal:

| Setting | Purpose |
| --- | --- |
| PrescriptionEvidence:ScannerEnabled | Set true when the clinical scanner is configured for this environment |
| PrescriptionEvidence:Host and Port | Trusted endpoint. Host defaults to localhost; port defaults to 13315 |
| PrescriptionEvidence:UseTls | Use TLS when the endpoint supports it. Verify the endpoint certificate and transport in the target environment |
| PrescriptionEvidence:TimeoutSeconds | 30 seconds by default, up to 90 |
| PrescriptionEvidence:MaxDefinitionsAgeHours | Maximum age accepted by the protocol, 72 hours by default |

Version and definitions are checked before and after content scanning. Definition changes or stale/unavailable definitions produce a retry state. Scanning is initiated by staff through the portal. Application checks and retry state remain usable when the scanner is unavailable. Live acceptance needs actual endpoint validation, a recovery and retention policy, a workflow for existing clean files after security advisories and sign-off by the real pilot staff.

## Migrations and verification

The source migrations were generated with an unused design-time PostgreSQL connection. The [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201093938_PrescriptionEvidence.cs) adds the attachment table and a tenant/draft composite key. The [IAM migration](../../src/Backend/Persistence/LP.Persistence/Features/IAM/Migrations/PostgreSql/20261201093946_PrescriptionEvidence.cs) adds clinical.evidence and its action reference. The [ControlPlane migration](../../src/Backend/Persistence/LP.Persistence/Features/ControlPlane/Migrations/PostgreSql/20261201093956_PrescriptionEvidence.cs) adds its catalogue entry. The upgrade paths are additive. Reverting the Operations migration would remove the attachment table and its stored files.

The acceptance run exercises quarantined download denial, unavailable scan retries, clean and blocked results, encrypted storage, tamper denial, branch/tenant/draft scope, separate permission and MFA. The unit tests check expired scan leases, request-body privacy and the inherited ClamAV protocol. The disposable PostgreSQL tests include fresh and upgrade paths.

Patient allergy history, interaction provenance, approved diagnosis sources, disconnected evidence synchronization and professional release have their own remaining acceptance cases. [Delivery checklist](../planning/09-Delivery-and-Decisions.md#m8-delivery-slices).


Locally verified on 1 December 2026. Release solution build, 341 unit tests, 72 architecture tests and six scoped PostgreSQL/API cases passed. The six cases include both new evidence cases, intake regression and fresh/upgrade migrations. The unit suite includes existing ClamAV protocol tests after the shared protocol extraction. The clinical API cases use a synthetic scanner to exercise the decision boundary. A configured live clinical scanner, key recovery and a human-operated browser walkthrough remain separate acceptance checks. Evidence logs and TRX files are local under tmp/verification/prescription-evidence and tmp/prescription-evidence-*.log. No application database upgrade was performed.
