# Kenya professional policy and branch authority

M7.1 engineering implementation locally verified, 1 December 2026. M7.2 actual pilot professional review remains open. Pilot jurisdiction Kenya confirmed by the owner on 1 December 2026.

## Implementation boundary and acceptance plan

Operations owns branch duty assignments, stable professional registration identities, reviewed licence evidence, branch practice permits, immutable professional policy versions and append-only access audit. IAM remains independent and supplies current human-account eligibility through its existing stable contract. M8 owns prescription/patient-specific professional decisions; an M7 eligibility result is a current domain check, not a prescription release or transferable token.

Named role assignments grant no IAM permissions. Online routes additionally require current MFA, live permission/module authority and an active human. Professional eligibility requires the same actor's current Professional branch duty, reviewed current licence, current branch permit and approved policy. Administrative/cashier/storekeeper labels and stock.consume certificates confer no professional eligibility. Both Pharmacist and PharmaceuticalTechnologist are distinct supported qualification types; the approved branch policy controls action scope for each. Specialist qualifications and scope details need explicit policy/evidence review, not inference from a label.

Policy preparation and approval are separate actors. Approval is by the policy's named responsible professional using their own current reviewed credential, branch duty and live permission/MFA. Expiry/revocation of that evidence blocks new authority; a newer effective policy never silently falls back to an older expired/revoked version. A new licence/policy review preserves earlier records. Active professional registration identities cannot be silently reassigned. Independent reviewed retirement preserves the old identity and withdraws its authority; corrected evidence receives a new identity and requires a new policy review. Evidence is manual attestation with a private reference, not an automated PPB verification claim.

Initial offline professional permission is explicitly disabled. M6's 12-hour inventory duration does not imply clinical permission. No M7 clinical action is executed offline and no prescription workflow is enabled here; M8 must implement and validate its separate patient/supply-specific authority before any broader offline clinical policy is enabled. Existing committed inventory history remains uploadable under its original protocol.

Verified technical checks: independent identity/credential review; tenant/branch/role/MFA/permission denial; revoked/expired human, duty, licence, premises and policy; exact replay/change denial; concurrent policy activation and stable registration ownership; future/expired policy and no stale fallback; bounded queries and retained audit; actual component and signed-in browser evidence clearly separated; source-only additive migrations on disposable PostgreSQL; full relevant regression and local commit hooks.

## Kenya source register and review limits

- [Pharmacy and Poisons Act, Kenya Law](https://kenyalaw.org/akn/ke/act/1956/17/eng%402023-12-11), especially professional registration/licensing and premises provisions. Reviewed 1 December 2026; the consolidated text available here is dated 11 December 2023. Confirm subsequent amendments with the responsible reviewer before live policy acceptance.
- [PPB Good Pharmacy Practice Standards publication](https://web.pharmacyboardkenya.org/download/good-pharmacy-practice-standards/), published 11 November 2026, with the signed 2026 standards available from that page. The standards distinguish professional qualifications and practice settings; this code does not translate every clinical/regulatory rule automatically.
- [PPB implementation clarification](https://web.pharmacyboardkenya.org/ministry-clarifies-implementation-of-2026-good-pharmacy-practice-standards/), 19 October 2026, confirms continued technologist practice within legal scope and facility-dependent implementation. Read with the standards; do not infer a blanket pharmacist-only rule or adopt a facility classification without review.

A named pilot professional reviewer, actual licence/premises evidence, approved action scope, controlled-medicine policy, substitution and emergency/offline policy remain real clinical acceptance inputs. No synthetic fixture or engineer approval substitutes for them. The implementation can be verified with synthetic review evidence while live policies stay inactive.

## Role and action matrix

Role templates group explicit IAM permissions; duty records and qualification evidence remain separate. Permission labels do not establish legal competence.

| Operator | Application permissions / duty | What the implemented boundary permits |
| --- | --- | --- |
| Platform operator | Existing protected platform operations | Tenant operations and support under their existing grants; no professional authority arises from platform status |
| Chain administrator / evidence operator | professional.access/view/manage/verify; chain administration template | Prepare branch duties/policies; review another human's licence evidence; record premises evidence; view retained chain audit. This template does not include clinical assessment or policy approval permissions. |
| Branch manager | BranchManager duty plus explicitly granted permissions | Own duties are visible. A branch-manager duty grants no chain-wide personnel access or clinical authority. Broader branch administration remains an M17 acceptance item. |
| Named pharmacy professional | Professional duty, reviewed qualification and separate professional access/approve/review/substitute/release/restricted permissions as granted | Own evidence/designated policy review; action eligibility only for the current branch policy and qualification. A policy preparer cannot approve their own draft. A generic professional template must not grant chain-wide personnel visibility. |
| Cashier | Cashier duty and future sales/payment permissions | No professional decision or policy approval from cash collection; checkout is M10/M11 |
| Storekeeper | Storekeeper duty and separately granted stock permissions | No professional decision from stock custody or an inventory key |
| Finance operator | Finance duty and future financial permissions | No professional decision from financial administration |

The new duty records do not retroactively restrict or expand established chain-wide stock administration routes. SRS-TEN-02 remains partial until M17 completes all product branch-role scopes. Professional action eligibility is branch-bound here; full patient/product-specific clinical rules remain M8.

## Operating workflow

1. Use trusted IAM administration to grant the required explicit permissions. Do not promote an existing role merely because a new permission was seeded. The chain administration and pharmacy professional templates are separate and do not assign themselves to existing accounts.
2. Record personal licence evidence under a different active human verifier. Qualification, registration/enrolment, practice licence, exact start/end instants and private evidence reference are separate fields. Dates entered in the management UI are UTC and the end is exclusive; interpret actual Kenyan licence dates with the reviewer before entering their UTC cutoffs. No default licence term or automated registry check is claimed.
3. Assign the professional to the actual owned branch with an explicit end instant and reason. Assignment is not a permission grant. A new assignment for the same duty requires explicit revocation of its predecessor.
4. Record current branch premises/practice evidence and the reviewed facility category. A premises reference cannot silently move to a different branch. Renewals create new immutable revisions.
5. Prepare a numbered KE policy version, name its responsible professional, choose action scope separately for pharmacists and pharmaceutical technologists, retain actual restrictions/review rules and source references, and set bounded effective/expiry instants. Defaults confer no actions. The policy remains Draft.
6. The designated professional signs in personally with current MFA, reads their own policy/evidence, selects their own current reviewed credential and records a private review evidence reference. The policy validity must fit inside their current licence/duty and the branch permit. Another actor's credential cannot approve it; preparation and approval must be different people.
7. Check current authority for a specific action/branch. The API independently checks action permission and MFA, then resolves current human, duty, latest policy, latest premises, responsible reviewer and current personal licence. The response is a diagnostic snapshot, not a transferable grant, executed supply or permission to reuse later.
8. Revoke with a reason when evidence or scope changes. For a registration error or whole-identity withdrawal, a different authorized evidence reviewer retires the original identity; corrected registration evidence receives a new identity. Earlier credentials remain readable and cannot authorize new work. Recheck before new work. A renewed licence or premises revision requires a new policy review; the old evidence remains retained. Latest effective revocation/expiry does not revive older approvals. Historical M6 inventory entries retain their original ingestion/settlement rules.

The current online clinical assessment actions are review prescription, authorize substitution, release supply and restricted supply. These names describe eligibility checks, not implemented M8 prescription transitions. The future clinical workflow must enforce its own item/patient/prescription rules and recheck current IAM/domain authority under its reviewed transaction boundary immediately before mutation. Text in the policy is retained review evidence, not an executable rules engine.

## Kenya pilot rehearsal profile

Use this fictional profile in a disposable development or QA tenant. It gives M8 a concrete workflow to build and rehearse while the live pilot site and professional are being selected.

Start with an established walk-in community pharmacy in a multi-branch chain. Use PPB's **Retail** premises type for the business profile and the GPP **Level 2 Dispensing Pharmacy** category as the rehearsal assumption. Section 4.3.1 covers OTC and selected prescription dispensing, labelling and counselling. This fits the first branch workflow. For the real branch, prefer an existing retail site with steady prescription traffic, a named on-site professional and two Windows tills. Verify its actual category and licence with the operator and PPB. [PPB retail register](https://practice.pharmacyboardkenya.org/LicenseStatus?ftype=retail2023&register=facilities), [2026 GPP standards, Table 4.1-2 and Section 4.3](https://web.pharmacyboardkenya.org/download/good-pharmacy-practice-standards/), [PPB implementation clarification](https://web.pharmacyboardkenya.org/ministry-clarifies-implementation-of-2026-good-pharmacy-practice-standards/).

| Field | Rehearsal value |
| --- | --- |
| Tenant and first branch | Lantern Community Pharmacy (fictional), Nairobi Demo Branch (DEMO-NBO-01), Kenya |
| Premises type and GPP category | Retail community pharmacy, Level 2 Dispensing Pharmacy (rehearsal assumption) |
| Premises and permit references | DEMO-KE-PREM-NBO-01, DEMO-KE-PERMIT-NBO-01, evidence DEMO-KE-EVID-PREM-01 |
| Responsible reviewer | Nia Mwanga (fictional pharmacist), nia.mwanga@example.test, M7 Professional branch duty at DEMO-NBO-01 |
| Personal registration and practice references | DEMO-KE-PHARM-001, DEMO-KE-PRACTICE-001, evidence DEMO-KE-EVID-CRED-01 |
| Evidence verifier and policy preparer | Sam Kito (fictional chain administrator), sam.kito@example.test, a separate MFA-enabled human account |
| Evidence and duty validity | Start personal and premises evidence one day before rehearsal. Expire both and the branch duty 30 days after rehearsal. Enter UTC instants with exclusive end times. |
| Policy | KE version 1, effective at the rehearsal time and expiring seven days later. Nia reviews using her own current credential and MFA session. Use review evidence DEMO-KE-EVID-REVIEW-V1. |
| Policy scope | Pharmacist: Review Prescription and Release Supply for synthetic routine scenarios. Leave Substitute and Restricted Supply unchecked. Start the technologist mask empty for this scenario. Test a separate reviewed scope with technologist authority where applicable. |
| Tills and second branch | Two independent Windows till profiles at DEMO-NBO-01. Add DEMO-NBO-02 in the same tenant for a wrong-branch test and a separate test tenant for isolation. |

Use the generated IAM account IDs and branch ID when entering evidence. Sam records the credential and premises, assigns Nia's branch duty and drafts the policy. Nia approves it using her own account. Rehearse an approved online check, a different branch, revoked evidence, a cashier attempting professional release, and an offline professional request. M8 can use synthetic patient and prescription records to rehearse its workflow. Start with walk-in OTC and routine prescription cases. Pharmacy staff review the real item scope and actions before live use. The rehearsal leaves controlled supply, substitutions and offline professional decisions outside its first policy. Reserve the 12-hour shift for the existing inventory authority.

All DEMO- references are application test values. Keep the actual premises category, current practice and premises licences, and signed policy review in the real pilot's private records. Confirm the appointed superintendent for each site and arrange qualified coverage for operating hours. [PPB licensing and pharmacy practice FAQ](https://web.pharmacyboardkenya.org/faq-pharmacy-practice/).

## Pilot professional review input

The engineering workflow is testable with synthetic evidence. Live policy acceptance requires the actual pilot's responsible Kenyan pharmacy professional and actual premises category. Use this review form; enter private licence documents/references through the permission-protected application, not a public repository.

| Review item | Current position / needed outcome |
| --- | --- |
| Market / jurisdiction | Kenya - confirmed by the product owner on 1 December 2026 |
| Pilot premises category and applicable scope | Needs the actual pilot branch classification and reviewed premises evidence |
| Responsible professional | Needs the named appropriately qualified reviewer; their registration/practice validity and branch duty must be recorded privately |
| Pharmacist / technologist action scope | Needs a reviewed action matrix for this setting; no blanket rule is inferred from a role title |
| Restricted medicines, substitution and release controls | Needs approved clinical policy and source/evidence reference before M8 enables those workflows |
| Professional offline operation | Disabled in this M7 implementation; a later M8 design needs explicit freshness, reauthentication, revocation and supply-specific controls, independently of the confirmed inventory shift duration |
| Evidence privacy and retention | Private references only in this feature; no legal retention duration is inferred from technical no-delete records |
| Acceptance | Named reviewer, date, policy version, applicable premises and evidence reference; no real sign-off has been supplied by synthetic tests |

## Source migrations and reproducible verification

The additive PostgreSQL source migrations are `20261201033210_ProfessionalBranchAuthority` (IAM permissions/navigation), `20261201034507_ProfessionalBranchAuthority` (ControlPlane catalogue/templates) and `20261201035554_ProfessionalBranchAuthority` (Operations retained evidence/policies). Their Up paths insert/update catalogue seeds and create six tables/indexes; no existing business table or row is dropped. Existing accounts receive no automatic professional role assignment. Disposable-database tests exercise the migration chain; an application upgrade remains a separate operation.

Operations keeps integer action masks locally because the inherited context convention stores ordinary enums as strings. Tenant/composite branch foreign keys, active registration ownership indexes, explicit revision uniqueness and bounded validity checks are in the database. Clinical evidence retains source/reviewer references without introducing an IAM database foreign key or cross-context persistence dependency.

```powershell
dotnet build LlanPharm.slnx -c Release --no-restore -p:UseSharedCompilation=false
dotnet test tests/LP.Tests.Unit/LP.Tests.Unit.csproj -c Release --no-build --no-restore
dotnet test tests/LP.Tests.Architecture/LP.Tests.Architecture.csproj -c Release --no-build --no-restore
dotnet test tests/LP.Tests.Integration/LP.Tests.Integration.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~StockFoundationTests|FullyQualifiedName~OperationsTenantIsolationTests|FullyQualifiedName~FreshStarterPostgreSqlMigrationTests|Category=ProfessionalAcceptance"
./scripts/check-package-policy.ps1
```

The existing published till output and browser dependency setup are prerequisites for the inherited PWA regression cases; follow the M6 record. The professional component test writes synthetic manager/reviewer HTML locally. After that test, run `node tests/LP.Tests.Browser/professional-access-visual.mjs` with Playwright available; Windows may set `LLANPHARM_BROWSER_CHANNEL=msedge`. The script reads restored MudBlazor/scoped application styles, blocks every browser network request, checks all visible panels at 1440 and 390 pixels and keeps screenshots under ignored `tmp/verification/professional-access`. An externally provided node-module directory may be selected with `LLANPHARM_NODE_MODULES`.

| Acceptance boundary | Executable evidence |
| --- | --- |
| Same-account evidence, independent named policy approval, qualification/action separation | Professional domain invariants and StockFoundationTests.Professional |
| Current branch/tenant eligibility, expiry, revocation and no stale fallback | Real PostgreSQL/API professional cases, including four evidence-revocation cases |
| Replay, renewal, registration correction and retained history | Professional API changed-content, monotonic-policy and identity-retirement cases |
| Live permission removal and deactivation | PlatformIamSignInTests.Professional: real password/TOTP/JWT sessions; role labels alone denied |
| Manager versus own-review visibility | Actual Blazor HtmlRenderer component with real API data, followed by local Edge layout checks |
| Existing inventory and tenant boundaries | Full selected stock, isolation, migration and published-PWA regression cases |

## Verification status

Final local verification on 1 December 2026:

- Full Release solution build: passed, zero errors; existing and new analyzer warnings remain (769 warnings in the full rebuild). Final CSS-only portal rebuild: zero warnings/errors.
- Full unit suite: **337 passed**, zero failed/skipped; full architecture suite: **72 passed**, zero failed/skipped.
- Selected PostgreSQL/API/migration/component/published-PWA regression suite: **70 passed**, zero failed/skipped, in 9 minutes 37 seconds. This includes real password/TOTP/JWT professional access tests and the registration-correction/history case.
- Local network-blocked Edge layout check: all six manager and two self-review panels passed at **1440 and 390 pixels**, with matching table columns, no clipped cells and no page overflow. Eight final screenshots were kept locally; desktop policy and narrow policy/reviewer screenshots were visually inspected. A long credential selector's intrinsic grid width and narrow table labels were corrected before the final passing check.
- Focused source layout: 88 handwritten C#/Razor files checked, zero remaining formatting changes; 19 formatter preservation fixtures passed. Final edited test files were formatted separately. Package-policy and whitespace checks passed. The normal local commit hook runs the four migration guardrail tests; it is not bypassed.

Evidence is local and ignored by Git: `tmp/professional-corrected-build.log`, `tmp/professional-final-tests-build.log`, `tmp/professional-final-unit.log`, `tmp/professional-final-architecture.log`, `tmp/professional-final-integration.log`, `tmp/professional-responsive-build.log`, `tmp/professional-responsive-visual.log` and the three `professional-*.trx` files plus HTML/PNG under `tmp/verification/professional-access`. Earlier diagnostic logs/screenshots are retained as failure history and are not final acceptance evidence. The delivery commit subject is `feat: add Kenya professional branch authority`; locate it with `git log --oneline --all -- docs/development/professional-branch-authority.md`.

The CI filter now selects the real professional-session acceptance cases. Automatic approval review rejected adding new screenshot uploads because the content/destination had not been authorized for external CI storage. The safe local-only screenshot workflow above completed; no new screenshot upload or professional visual CI step was added.

These are engineering checks on synthetic data and disposable databases. The component layout uses HtmlRenderer output, not a human-operated signed-in portal; the real password/MFA tests exercise API sessions. Actual Kenyan professional/premises evidence, clinically reviewed policy, human workflow acceptance, hardware/providers, deployed recovery and pilot release remain open. M8 prescription decisions, patient data, quantity/label/interaction rules and restricted-item enforcement have not been implemented by M7. No application database update, deployment or remote push was performed.
