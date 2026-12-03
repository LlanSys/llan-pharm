# Connected prescription release decisions

M8.4a adds a release decision and quantity authorization to the connected Clinical Intake workflow. Use synthetic patients and medicines with the [Kenya rehearsal profile](professional-branch-authority.md#kenya-pilot-rehearsal-profile). Actual branch policy and product scope need the responsible pharmacy professional's sign-off. [PPB Good Pharmacy Practice Standards](https://web.pharmacyboardkenya.org/download/good-pharmacy-practice-standards/).

## Rehearse the workflow

1. Attach the prescription and wait for its scan status to become Clean. Record the observed prescription issue date and validity end. Save the current safety record with observed allergy history and the manually checked interaction source, scope, release and reported source validity.
2. Prepare the [structured regimen](prescription-regimens.md) using the approved product and verified formulation. A different authorized person confirms its label and quantity. Open **Release decisions** from the latest regimen revision.
3. The named responsible professional with Professional Release and Professional Approve reviews the exact product for the branch and records the scope evidence for the active policy. Choose Routine, Restricted or Excluded. Only Routine can authorize quantity. Mark partial authorization explicitly if the reviewed scope allows it. A new rule supersedes the earlier rule for that product and policy. A policy or premises change requires current reviewed scope.
4. An authorized professional records a Hold with its rationale, including any substitution concern, or authorizes a quantity against the exact reviewed label. Select the clean attachment, review the latest safety information and record the decision rationale and safety assessment. A subsequent decision uses the latest sequence number and records its own evidence.
5. Use another staff session to attempt the same remaining quantity. One successful authorization reduces the shared balance. A hold preserves the earlier authorization history. Approved quantities in this screen are authorizations. Physical collection and stock posting require the checkout integration.

## Authorization rules

- Current MFA, explicit clinical permissions and Professional Release, active human account, branch duty, reviewed qualification and current approved policy and premises are required. A rule write also requires Professional Approve and the policy's named responsible professional. The rules differ by exact reviewed product and branch policy. Product name, catalogue category and administrator status do not grant authority.
- The prescription date is compared with Kenya local dates and the recorded validity end. Authorization requires the latest reviewed regimen under the current policy and the same approved product and formulation. Missing or restricted product rules block authorization. This slice keeps whole-container products outside its routine quantity workflow.
- The latest safety revision must record allergy history and include manual interaction evidence within its reported validity. The clinician records the alert assessment. Manual evidence remains limited to its documented source and scope. The chosen attachment must be clean, belong to the same intake and pass decryption, length, file type and checksum verification at authorization. Controlled supply and substitution authorization require their own reviewed controls.
- The Operations transaction holds the tenant lock across scope, authority, evidence, expected sequence and quantity checks. The ledger totals earlier authorizations by stable intake and line ID. Competing operations using the same expected sequence cannot both commit. An exact retry returns its retained decision after the current release authority check. A correction with an authorization on an earlier regimen revision requires reconciliation before any further authorization. A hold records a decision without restoring the earlier quantity.
- The portal shows prescribed, authorized and available-to-authorize quantities. It captures neither a batch handover nor actual supplied quantity. M8.4b coordinates fulfillment, evidence and grant settlement with M10's checkout and stock posting. Disconnected authorization and competing till consumption acceptance need the reviewed DEC 05 and DEC 10 controls.

## Persistence

The [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201132905_PrescriptionRelease.cs) adds the retained rule and release decision tables. Composite references bind exact regimen lineage and branch policy scope within the tenant. Sequence and operation uniqueness protect concurrent decisions and retry identity. The decision payload is protected for its tenant and record ID. Clinical release routes use the intake request privacy boundary and no-store responses.

## Local verification

The final Release build, 345 unit tests, 72 architecture tests and 29 selected PostgreSQL and API tests passed. The integration suite applied and reran the migration on disposable PostgreSQL. Tests covered competing authorizations, exact retries, retained holds, rights revocation, restricted and superseded rules, full-quantity policy, stale or wrong safety evidence, pending and corrupted attachments, and a corrected regimen with an earlier authorization. [Release integration tests](../../tests/LP.Tests.Integration/Features/Operations/StockFoundationTests.PrescriptionRelease.cs).

Signed-in portal acceptance, printed labels, actual pilot authority and catalogue review, checkout posting, and disconnected fulfillment remain open. [Delivery checklist](../planning/09-Delivery-and-Decisions.md#m8-delivery-slices).
