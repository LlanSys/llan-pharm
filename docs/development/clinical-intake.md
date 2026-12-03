# Patient identity and prescription intake

M8.1 starts with the Kenya rehearsal profile and the Operations context. It covers patient lookup, registration, governed duplicate linking and prescription intake drafts in the connected Blazor portal. See the [Kenya rehearsal profile](professional-branch-authority.md#kenya-pilot-rehearsal-profile).

## Workflow

1. Give approved rehearsal staff the explicit permissions they need in the test tenant. Clinical View allows intentional name-prefix or exact ID lookup. Clinical Register adds patient registration. Clinical Merge adds duplicate linking with a reason. Clinical Intake adds access to prescription intake at active owned branches where the current actor has a Professional duty. Every action requires Clinical View and current MFA. New permissions are defined in the catalogues without attaching them to existing roles or role templates.
2. Search before registering. Use the full name or an existing patient ID. The search returns at most 25 matches. Refine a broad match. Register a name and an optional known date of birth. This gives a prescription a stable tenant-owned reference. OTC and checkout integration remain in M10.
3. For a confirmed duplicate, mark the source as duplicate, select the surviving record, enter a reason and confirm that both refer to the same patient. The transaction adds an actor-attributed merge fact. Both patient records and all original prescription references remain available. The surviving record returns history for itself and its aliases within the selected branch. A record that already has aliases must remain the survivor so every link resolves in one hop. Look up a merged record to open its survivor.
4. Select the patient and one of your current branches. Enter the prescription source, observed prescriber name and registration reference, issue date and any stated validity date. A missing validity date remains unspecified. The intake workflow records the supplied information as a draft. It establishes neither prescriber verification nor professional release.
5. Use Nia's rehearsal professional duty at the first demo branch. To check separation of access, give Sam registration or merge permissions without an intake duty, then test a second branch and a separate tenant.

## Data and authority

- For a disposable local tenant, use the existing opted-in DevelopmentSeed bootstrap with MFA, then delegate only the required keys to the rehearsal staff through IAM. The bootstrap obtains available catalogue permissions. Ordinary role assignments must follow the existing delegation rules. See the [local setup guide](starter-setup.md).
- Patient lookup is explicitly tenant-wide within the pharmacy chain for staff granted clinical.view. Intake history and writes are branch-specific and recheck current Professional duty. Patient groups or separately governed legal entities that cannot share a patient directory need a tighter, reviewed sharing policy before live use.
- The three records are PatientRecord, PatientMerge and PrescriptionIntake. Tenant-scoped references protect patient and branch ownership. All three retain the actual actor and operation intent. Tenant and operation uniqueness support identical retries without creating duplicates. The application verifies all preconditions before writing and serializes writes with the existing Operations tenant transaction lock. Drafts stay linked to their original patient ID across merges.
- The connected API receives patient lookup terms in POST bodies, excludes clinical intake bodies from debug logs and returns no-store responses. These operations use no application result cache or till storage. Patient intake needs special care with retention, correction rights and operational access in the real pilot. Data collection is limited to what this workflow needs. [Kenya ODPC health data guidance](https://www.odpc.go.ke/wp-content/uploads/2024/02/ODPC-Guidance-Note-on-Processing-of-Health-Data.pdf#page=14).
- A Professional duty plus explicit intake access authorizes recording draft metadata. The [prescription evidence workflow](prescription-evidence.md) adds private attachments and visible quarantine status. The [prescription safety workflow](prescription-safety.md) adds encounter safety history and diagnosis provenance. The [prescription regimen workflow](prescription-regimens.md) adds structured directions, quantity explanations and independently reviewed labels. M8.4 owns clinical release and fulfillment. Live clinical use requires the pilot reviews already recorded in the delivery plan.

## PostgreSQL source migrations

- Operations [20261201055631_ClinicalIntake](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201055631_ClinicalIntake.cs) creates the three intake tables, indexes and tenant-aware foreign keys.
- IAM [20261201055727_ClinicalIntake](../../src/Backend/Persistence/LP.Persistence/Features/IAM/Migrations/PostgreSql/20261201055727_ClinicalIntake.cs) adds four permissions, navigation and the route definition.
- ControlPlane [20261201055804_ClinicalIntake](../../src/Backend/Persistence/LP.Persistence/Features/ControlPlane/Migrations/PostgreSql/20261201055804_ClinicalIntake.cs) adds the matching catalogue entries.
- IAM [20261201060610_ClinicalIntakePermissionReference](../../src/Backend/Persistence/LP.Persistence/Features/IAM/Migrations/PostgreSql/20261201060610_ClinicalIntakePermissionReference.cs) adds the resource and action labels for the permission editor.

The Up paths create new records and tables. The Down path removes the intake tables and their data. Treat an application upgrade or rollback as a separate operation. Local tests apply migrations to disposable PostgreSQL.

## Verification scope

Verify duplicate replay and changed-input rejection, preserved pre-merge draft history, current branch assignment, cross-tenant denial, independent permissions/MFA, sensitive logging and additive PostgreSQL migrations. Use the real API and disposable database with synthetic records. The connected page uses the existing backend client session and navigation policy.

The delivery record tracks the test outcome and remaining gates in [09](../planning/09-Delivery-and-Decisions.md#current-delivery-checklist).

## Local verification on 1 December 2026

- The Release solution build and final integration-project rebuild passed. Package policy and focused source formatting passed.
- All 339 unit and 72 architecture tests passed. A 28-case regression run passed 27 cases, including both new clinical intake cases and the professional authority regressions. The browser enrollment case stopped before launch because Playwright was unavailable to the selected Node runtime.
- The focused rerun with the installed Playwright runtime and the complete migration chain passed all five cases. It covered both intake cases, fresh and upgrade migrations, and browser enrollment with lost-response recovery and offline reload. No case was skipped in that rerun.
- The intake cases prove preserved original patient history, correct surviving-patient lookup, same-operation retry under concurrency, changed-input rejection, tenant isolation, current branch duty, MFA and separately required permissions. The privacy cases verify clinical request-body exclusion under debug logging. The connected intake page built successfully. Human-operated portal acceptance remains open.

Local evidence is under ignored tmp/verification/clinical-intake in clinical-unit.trx, clinical-architecture.trx, clinical-integration.trx and clinical-final.trx. All patient and prescription examples used synthetic records. The migrations ran against disposable databases. Private prescription evidence, professional release and live pilot policy remain in the subsequent milestones.
