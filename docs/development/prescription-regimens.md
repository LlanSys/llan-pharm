# Structured prescription regimens and reviewed labels

M8.3 adds structured prescribed directions to a prescription intake draft. Start with the [Kenya rehearsal profile](professional-branch-authority.md#kenya-pilot-rehearsal-profile) and a reviewed fictitious medicine. Use separate named branch staff accounts to prepare and review. Arrange independent coverage for branches staffed by one person per shift. The draft panel shows the selected prescription's issue date, prescriber and source before entry.

## Record the prescription as written

A staff member with Clinical View, Clinical Intake and Clinical Regimen permissions, a current MFA session, active human account and Professional branch duty can open the draft. Select a medicine with an approved product and independently verified formulation. Regimen units and route are compared with the reviewed product and formulation when the draft is prepared. The source versions and unit are retained in the revision.

Record one fixed interval, explicit calendar, or as-needed segment for a standard line. Taper and multi-segment lines accept ordered, non-overlapping segments with explicit start and exclusive end. Input dates are Kenya local time and stored as UTC. The fixed interval counts the first administration at the start and repeats at the specified whole-hour interval. A calendar counts only its entered times. As-needed instructions capture the reported indication, minimum interval and maximum administrations in 24 hours. The system retains these prescribed bounds for review.

Preserve the original direction verbatim in the draft. Common ambiguous forms such as OD prevent review until the recorder enters a clarification reference and represents the confirmed direction in structured fields. The program does not guess a meaning. Generated directions spell out the selected route and render meal timing only when it was explicitly supplied. For each-eye entries the user enters a per-eye dose and a reviewer supplies the total amount. See [ISMP's error-prone abbreviations guide](https://www.ismp.org/system/files/resources/2021-02/Error%20Prone%20Abbreviations%202021_0.pdf#page=2) and [PPB Good Pharmacy Practice Standards](https://web.pharmacyboardkenya.org/download/good-pharmacy-practice-standards/) for pilot review.

## Explain quantity and review the exact label

- Automatic suggestions cover a single oral fixed interval or explicit calendar with matching supported base units, compatible route and an exact whole-unit total. The reasoning lists the count, dose and result. Unit spelling aliases do not convert concentration, strength, pack size or dose dimensions. A mismatch, fractional total or unsupported unit blocks confirmation and explains the input to correct. The calculation performs no rounding.
- An as-needed, taper, multi-segment or non-oral line keeps its directions and requires the reviewer to enter a confirmed total in the approved base unit. It receives no automatic quantity. The reviewer compares this entry and the draft label with the prescribing evidence.
- A different person with explicit Professional Review permission and active M7 authority confirms the exact latest revision. Authority, current product source and expected lineage are checked inside the Operations transaction. The retained review includes the label, quantity, author identity, policy version, credential, branch duty, premises and evidence reference. Fixed suggestions must be confirmed exactly. A new revision retains prior review history and starts without approval.
- This workflow captures review evidence for the connected intake. The [connected release workflow](prescription-release.md) records professional decisions and bounded authorization. Fulfillment and stock posting integrate with M10. Label printing and hardware acceptance remain separate. Live use still requires the actual pilot's M7.2 professional sign-off and applicable source approval.

## Data and verification

Regimen requests and label reviews are protected for the tenant and exact revision through the existing application key ring, with separate encryption purposes for authoring and review. A tenant/intake foreign key and unique line revision preserve scope. Expected revisions and stable operation IDs prevent overwrites and duplicate saves. All records are tied to the original intake through identity merges. Only an unreviewed latest revision can receive review. The historical view shows superseded revisions separately from current ones. Review replay rechecks live access and is limited to the current revision.

The authoring and history endpoints share the existing clinical no-store and request privacy boundary. The connected portal keeps details off the offline till. Recovery and retention remain pilot gates. The source migrations are additive on upgrade.

- [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201123949_PrescriptionRegimen.cs) creates the revision table and indexes. Its rollback removes retained regimens and labels.
- [IAM migration](../../src/Backend/Persistence/LP.Persistence/Features/IAM/Migrations/PostgreSql/20261201124001_PrescriptionRegimen.cs) adds the Clinical Regimen permission and its editor reference.
- [ControlPlane migration](../../src/Backend/Persistence/LP.Persistence/Features/ControlPlane/Migrations/PostgreSql/20261201124011_PrescriptionRegimen.cs) adds the matching permission catalogue entry.

## Local verification

The Release solution build passed. The regression run passed 344 unit tests, 72 architecture tests and 27 selected PostgreSQL, API and migration tests. A final focused run of both regimen API cases passed after the editor corrections and the added manual quantity confirmation assertion.

The cases exercise explicit calendar times, exact interval counts, omitted meal directions, unresolved shorthand, manual as-needed quantity confirmation, incompatible units, fractional totals, independent review, policy revocation, revision replacement and cross-branch and tenant denials. The migration test applies and reruns the retained contexts on disposable PostgreSQL. [API test source](../../tests/LP.Tests.Integration/Features/Operations/StockFoundationTests.PrescriptionRegimen.cs).

The connected editor compiled. Signed-in regimen usability, printed label readability, live catalogue and clinical review, and key recovery still require acceptance. [Delivery checklist](../planning/09-Delivery-and-Decisions.md#m8-delivery-slices).
