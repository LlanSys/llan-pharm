# LlanPharm - Living Architecture And Delivery Plan

> **Product work order:** [09 current delivery checklist](docs/planning/09-Delivery-and-Decisions.md#current-delivery-checklist) is the single product queue. M1-M6 are locally verified within scope; **M9.3 product lifecycle and container policies is locally verified**. M9.4 stocktake, transfer discrepancies and reorder proposals is locally verified. M10.1 approved prices is next; its [plan](docs/development/pricing-plan.md) is approved. M13.1 accounting ledger core, M13.2 stock valuation and postings, M13.3 VAT and the eTIMS data design, M13.4 payables, M13.5 cash and bank, M13.6 receivables with the sales and settlement contracts, M13.7 period close and financial statements, and M13.8 fixed assets are built ahead of M10-M12 ([plan](docs/development/accounting-plan.md)). M8.4b fulfillment and settlement remains open with M10. M7.2 Kenya pilot professional review remains open. See [08 requirement coverage](docs/planning/08-Verification-and-Traceability.md#traceability-matrix) for remaining SRS gates. The inherited template plans below remain historical/reference material.

> Active LlanPharm delivery: [requirements](docs/planning/README.md), [delivery stages and decisions](docs/planning/09-Delivery-and-Decisions.md), and [offline till foundation evidence](docs/development/offline-till-foundation.md). The offline storage foundation is complete. The latest locally verified slice covers [reviewed product lifecycle and container policies](docs/development/catalog-product-lifecycle.md). [Kenya professional policy review](docs/development/professional-branch-authority.md) remains open for the actual pilot. Prior implemented product milestone: [offline staff authorization and consumption reconciliation](docs/development/offline-staff-and-consumption.md), following [unused stock budget returns](docs/development/unused-stock-budget-returns.md), following [signed stock allocations](docs/development/signed-stock-allocations.md), following [legal ownership, catalog and stock foundations](docs/development/catalog-stock-foundation.md) and [secure enrollment](docs/development/branch-till-enrollment.md). The template roadmap below is inherited history, not proof that pharmacy workflows are implemented.

> Inherited SaaS delivery sequence: [Vendor, demo and tenant experience plan](docs/architecture/vendor-demo-tenant-experience-plan.md). Approved for incremental implementation; vendor-first slices with a mandatory vendor-owned demo tenant and tenant-isolation acceptance in every phase.

> Current starter baseline: IAM, Shared and ControlPlane only. The historical roadmap below records earlier implementation decisions; it does not require retention of removed business contexts. The active refactor/certification status is [domain-neutral-refactor-plan.md](docs/architecture/domain-neutral-refactor-plan.md). Six InitialStarter migrations target fresh databases only.


> Architecture adoption and downstream setup: [LlanPharm architecture and downstream delivery plan](docs/architecture/downstream-architecture-adoption-plan.md). Follow its phase ledger for this work.

> Domain-neutral refactor: complete (Phases 0-5 certified); history in [domain-neutral-refactor-plan.md](docs/architecture/domain-neutral-refactor-plan.md). Clone setup and verification limits: [starter-setup.md](docs/development/starter-setup.md). LlanPharm is self-contained; no separate repository or extraction revision is required.

> Last updated: 2026-12-01
>
> This file retains solution architecture guardrails and historical roadmap entries; document 09 owns the active product delivery checklist.
> It defines the architectural guardrails, execution order, and production-hardening specifications.
> Update it at the end of every meaningful work session.

---

## Reviewed product lifecycle and container policies — 2026-12-01

M13.1 adds the Accounting context: books per legal owner, a pharmacy chart, periods 1-12 plus 13, maker-checker journals, the idempotent posting contract and the trial balance. The [development record](docs/development/accounting-ledger-core.md) covers the rules and demo books. The Release build, 436 unit tests, 76 architecture tests and 201 integration tests passed; the browser check is open.

M13.2 feeds committed stock work into an idempotent posting queue with an exceptions screen, values stock at moving weighted average per legal owner and product, carries transfers through a stock-in-transit account, adds required adjustment reason codes and maker-checker write-downs, and reconciles the valuation to the inventory control accounts. The [development record](docs/development/accounting-stock-valuation.md) covers the rules and decisions. The Release build, 456 unit tests, 76 architecture tests and 206 integration tests passed; the browser check is open.

M13.3 adds tax codes per set of books with dated rates and a Kenya template whose KRA tax types stay unconfirmed until the tax owner confirms them, explicit dated product classification (an unclassified product cannot be taxed), tax snapshots on posted lines checked by the posting contract, a VAT summary per period reconciled to the VAT control accounts, and maker-checker VAT settlements and adjustments. The [development record](docs/development/accounting-vat-etims.md) covers the eTIMS data design and the decisions. The Release build, 480 unit tests, 76 architecture tests and 209 integration tests passed (1 skipped); the browser check and tax-owner review are open.

M13.4 adds supplier accounts, maker-checker expense invoices and credit notes (recoverable input VAT needs the supplier's eTIMS invoice number; a credit note never exceeds its invoice and settles it when posted), supplier payments from bank, cash or M-Pesa accounts with allocations, partial payments and advances, and aged payables, supplier statements and a reconciliation to the trade payables control account. The [development record](docs/development/accounting-payables.md) covers the decisions. Existing Accountant roles need the role template re-applied for the new permissions. Test counts and the browser check are in the pull request.

M13.5 adds registered bank, M-Pesa and branch cash accounts that take no manual journals, maker-checker receipts, payments and transfers, CSV statement import that must add up and follow on from earlier statements, suggested and manual matching, and a bank reconciliation report. The [development record](docs/development/accounting-cash-bank.md) covers the decisions. Existing Accountant roles need the role template re-applied for the new permissions.

M13.6 adds customer and scheme accounts with credit limits, maker-checker receipts, deposits and refunds with allocations, aged receivables, customer statements and a reconciliation to the receivables and customer deposits control accounts. It also adds the contracts through which sales (M10) and provider settlements (M11) post once, with a queue that keeps and retries anything the ledger refuses. Both contracts are verified with synthetic occurrences only. The [development record](docs/development/accounting-receivables.md) covers the decisions. Existing Accountant roles need the role template re-applied for the new permissions.

M13.7 closes periods against a checklist, with a separate permission and a kept reason to override a failed check. Closing a year moves its profit to retained earnings by branch and locks its periods for good. It adds the profit and loss and the balance sheet for a legal owner or a branch. Every report, on screen and as CSV, says what it does not hold yet. The [development record](docs/development/accounting-period-close.md) covers the decisions.

M13.8 keeps a fixed asset register by branch and category, depreciates it by itself after each month ends, and posts sales, write-offs and corrections with their gain or loss. Registering an asset posts nothing: its cost is already in the ledger. The [development record](docs/development/accounting-fixed-assets.md) covers the decisions. It is the last phase of the accounting plan.

M9.3 adds commercial product revisions, independently approved retirement, explicit undated lots and signed whole-container and pack multiples. The [development record](docs/development/catalog-product-lifecycle.md) covers historical descriptions, review and current eligibility. The Release build, till publish, 345 unit tests, 72 architecture tests, 72 scoped integration tests and 5 browser scenarios passed.

## Batch recall and till stock selection — 2026-12-01

M9.2 retains the recall notice and effective cutoff, applies the signed restriction on the till, and verifies FEFO picks against its own grant manifest. The [development record](docs/development/batch-recall-and-fefo.md) covers quantity conservation and offline constraints. The Release build, till publish, 345 unit tests, 72 architecture tests, 69 scoped integration tests and 4 browser scenarios passed.

## Reviewed pack conversions and retirement — 2026-12-01

M9.1 adds independently reviewed pack changes, barcode resolution to the active version and an explicit retirement trail. Stock posting checks captured packs under the same tenant transaction used to publish a revision. Earlier postings keep their original conversion. The Release build, 345 unit tests, 72 architecture tests and 68 selected Operations and migration integration tests passed. [Workflow and evidence](docs/development/reviewed-pack-lifecycle.md).

## Connected prescription release decisions — 2026-12-01

M8.4a binds professional release decisions to current branch and product rules, the reviewed regimen and current safety and attachment evidence. The [development record](docs/development/prescription-release.md) documents the bounded online authorization ledger and the remaining fulfillment work. The Release build, 345 unit tests, 72 architecture tests and 29 scoped PostgreSQL/API cases passed. M8.4b coordinates actual handover and settlement with M10.

## Structured prescription regimens and reviewed labels — 2026-12-01

M8.3 adds structured directions, a conservative quantity explanation, clarification references, and independently reviewed label revisions to connected prescription intake. The [development record](docs/development/prescription-regimens.md) covers the workflow, authority and limits. The Release build, 344 unit tests, 72 architecture tests, 27 scoped integration and migration tests, and both final regimen cases passed. Actual pilot acceptance under M7.2 and signed-in and printed label verification remain open.

## Prescription safety history and diagnosis provenance — 2026-12-01

M8.2b adds encrypted safety revisions for a connected intake. The panel distinguishes reported allergy history from Unknown, records manual interaction scope and freshness, and retains optional diagnoses from a locally configured reviewed ICD catalogue. The [development record](docs/development/prescription-safety.md) covers source configuration and scope. Release build, 343 unit, 72 architecture and eight scoped PostgreSQL/API cases passed. Live source approval under DEC 08 and M7.2 pilot review are open.

## Private prescription evidence — 2026-12-01

M8.2a adds encrypted attachments to connected prescription intake drafts. Staff can stage permitted files, check safety and download clean files with current branch authority. The [development record](docs/development/prescription-evidence.md) documents the durable scan states, independent scanner configuration and storage decisions. Release build, 341 unit, 72 architecture and six scoped PostgreSQL/API cases passed. M8.2b patient safety and diagnosis provenance, live scanner and recovery acceptance, and M7.2 actual pilot review remain open.

## Patient identity and prescription intake — 2026-12-01

M8.1 adds connected patient lookup and registration, explicit duplicate linking with preserved histories, and prescription intake drafts tied to current professional branch duty. The Kenya rehearsal profile supports synthetic cases. Release build, 339 unit, 72 architecture, and the focused final PostgreSQL/API/browser rerun passed. The [development record](docs/development/clinical-intake.md) explains permissions, retained records and verification. M8.2 private prescription evidence and the actual M7.2 pilot review remain open.

## Kenya professional policy and branch authority — 2026-12-01

M7.1 is implemented and locally verified: distinct pharmacist/technologist evidence, branch duties and premises, independent named policy approval, retained correction/revocation history, explicit live permissions and native manager/self-review UI. Kenya is confirmed. Full Release build, 337 unit, 72 architecture, 70 selected PostgreSQL/API/migration/component/PWA cases and all 16 desktop/narrow panel checks passed. Real password/TOTP/JWT API tests verify same-token permission removal and deactivation; static component layouts do not prove human portal acceptance. See [workflow and evidence](docs/development/professional-branch-authority.md). M7.2 needs the actual qualified pilot reviewer and premises category/policy acceptance. M8 clinical workflows and all later release gates remain open; no application database update, deployment or push occurred.

## Offline staff authorization and consumption reconciliation — 2026-12-01

Implementation milestone 6 delivers the technical inventory path: MFA/stock.consume self-authorization for branch-assigned humans, encrypted local staff keys, bounded offline reauthentication, atomic signed entries/outbox, idempotent quantity ingestion and complete-manifest/final-watermark settlement. Existing budget-only rights remain unspendable. Staff ActorId is retained separately from the system upload actor; use references are unique per window. A reconnect arriving during ongoing work is queued, and missing replies never delete evidence or release stock prematurely.

Local verification passed: Release build/publish, 330 unit, 72 architecture, 52 distinct scoped integration/component/browser and 25 Edge regressions, plus final desktop/narrow layout checks. The scoped run passed 51 cases and the corrected component-fixture assertion passed its focused rerun; details are preserved in the evidence record. See [workflow, evidence and limits](docs/development/offline-staff-and-consumption.md). This is a Stages 2/3 foundation, not delivery Stage 6 completion. Professional dispensing, sales/invoices/payments, hardware, human sign-in/MFA, lost-device recovery, deployed restore and pilot approval remain open. No application database or deployment is changed.

## Unused stock budget returns — 2026-11-30

Implementation milestone 5 adds durable till freezing, fresh device-proven manager handoff, retained signed receipts and atomic release of never-consumable version-1 budgets. Lost responses retain the freeze until read-only receipt recovery. Expiry/revocation still releases nothing; no physical stock movement is created. Full Release build, 323 unit, 72 architecture, 40 scoped PostgreSQL/API/migration/published-browser and 25 Edge storage/protocol cases passed. See [workflow, evidence and limits](docs/development/unused-stock-budget-returns.md). No application database or deployment was changed. Consumable-grant settlement, offline staff/professional authorization and restore fencing remain prerequisites for real checkout.

## Signed stock allocation foundation — 2026-11-30

The confirmed maximum is 12 hours per working shift. Signed device-bound budgets, immutable windows, retained holds, MFA/stock.allocate management, proof-protected delivery, offline verification and reservation-aware stock operations are implemented and locally verified. Evidence: full Release build, 316 unit, 71 architecture, 30 scoped PostgreSQL/API/migration/browser and 19 Edge module/storage cases passed; final component/layout verification also passed. Three migrations are generated, with no application database update or deployment. See [scope and evidence](docs/development/signed-stock-allocations.md). Staff/professional authority, consumption ingestion, settlement/surrender and recovery must precede authorized checkout; do not enable issuance alongside consumers that ignore holds.

## Database provider selection at fork time — 2026-11-25

`scripts/rename-template.ps1` requires `-DatabaseProvider SqlServer|PostgreSql|Both` and accepts `-ResetGitHistory`. Single-provider forks drop the other provider's code, migrations, tests, packages, infrastructure and CI branches via `scripts/database-providers.json` and `<db:Provider>` markers. The template-only `template-fork-check.yml` forks the template for each provider on every PR, and nightly with integration tests. See [database provider selection](docs/architecture/database-provider-selection.md).

## Operational follow-ups from the 2026-09-02 observability review — closed 2026-11-25

- **Retired publish-profile credentials: closed.** The two development App Services those publish profiles targeted no longer exist (deployments use Azure Container Apps), so the credentials are unusable. The profile files were never tracked and are gone from the working tree. Keep deploying via GitHub OIDC and managed identity; never reintroduce publish profiles or long-lived deployment credentials.
- **Azure observability mode: closed.** `main.bicep` and `stamp-isolated/main.bicep` take `observabilityMode` (`azure-monitor` default, or `otlp-only`), set through the `AZURE_OBSERVABILITY_MODE` variable. `otlp-only` provisions no Log Analytics or Application Insights and stores no Container Apps platform logs, while application telemetry stays on the provider-neutral OTLP path. Isolated stamps now also receive the OTLP endpoint. See [Azure CI/CD configuration](docs/development/azure-cicd-configuration.md#observability-mode). Not yet exercised in a live Azure deployment.

## Downstream baseline release — 2026-11-20

The reviewed code candidate is `654a260e4708a30e85753453f8b8a912a519ecc1`, based on current main. Its clean AdoptionRelease clone passes both Release builds, 281 unit and 70 architecture tests, live platform/customer password/TOTP onboarding, two-tenant settings/cache/audit isolation and restart continuity with bootstrap disabled. All 122 candidate integration cases pass with zero failures or skips, including real RabbitMQ. Phase 5 is qualified locally and ready for PR review. The release evidence and [phase ledger](docs/architecture/downstream-architecture-adoption-plan.md#phase-5-release-acceptance--2026-11-20) distinguish the local baseline from each product's deployment acceptance and the deferred Alderfield browser check.
## Downstream clone setup — 2026-11-20

The disposable LlanAdoption walkthrough passes both host builds, 70 architecture cases and 22 selected integration cases. Clone setup supports environment-based infrastructure ports, a database name derived from the renamed API prefix or an explicit override, a focused endpoint audit, and safe identical rename reruns. Evidence and remaining release acceptance are recorded in the [adoption ledger](docs/architecture/downstream-architecture-adoption-plan.md#phase-4-clone-walkthrough--2026-11-20).

## Tenant branding and sign-in terminology (2026-11-15)

Use tenant-owned display names and derived initials in auth/sidebar branding, with a neutral loading shell and Organization Code/Change Organization fallback. Keep workspace as the internal tenant-context concept and preserve IAM, stamp resolution, MFA and permission boundaries. See [tenant branding and sign-in](docs/development/tenant-branding-and-sign-in.md) for the UX contract and hostname-discovery boundary.

## Organization settings and workspace sign-in (2026-11-15)

Implement the vendor-owned presentation catalogue (UTC time zone, regional/date/time formats and default page size), real UI consumers, permission-protected revision-checked save/reset, tenant-scoped audit and SQL Server/PostgreSQL migrations. Preserve TimeProvider UTC decisions and existing identities. Resolve workspace before credential entry, show the organization's name and retain Change Workspace/manual fallback. See [organization settings](docs/development/organization-settings.md) for contracts and verification boundaries.

The organization settings save/reset workflow is the production reference for downstream vertical slices. Use its [file map and implementation recipe](docs/development/organization-settings.md#save-and-reset-reference-slice).

## .NET 10 dependency maintenance (2026-11-13)

Package versions are centralized in Directory.Packages.props, with native version overrides disabled and the existing exact MassTransit 8.x contract preserved. The source policy checks stable .NET 10 SDK/targets, approved package families, tool/image versions, source isolation, coupled-family alignment and audit enforcement. Dependabot proposes grouped weekly patch/minor updates; major upgrades and scheduler/messaging/formatter contracts require deliberate review. Root dependency changes trigger backend, frontend and container workflows. Docker restore stages include the central manifest, and the root SDK file is canonically lowercase global.json for Linux. See [package management](docs/development/package-management.md).

## Operational task assignment (2026-11-13)

Individual operational tasks now support claim, assignment, reassignment, release, My Tasks, unassigned/team views and append-only history. Assignee eligibility is rechecked from current account/workspace/MFA/permission state; management authority does not replace task action permissions. Source occurrence keys and revision checks fence stale/concurrent claims. Workflow resolution removes active work and a bounded TimeProvider-driven worker records completion. SQL Server/PostgreSQL ControlPlane and IAM migrations accompany this slice. See [operational task assignment](docs/architecture/operational-task-assignment.md).

## Authentication startup, attention and formatting (2026-11-13)

Authentication uses in-card branding and a stable public loading shell. Provider discovery and workspace selection finish before sign-in controls appear; same-origin initialization no longer reloads the document. Dashboard attention requires action authority, separates personal actions from shared team work and informational support readiness, explains reasons/next steps, and fences stale results after authority changes. The BT source-formatting workflow is available through `scripts/Format-Code.ps1` and the build-only LP.SourceFormatting tool. See [UI conventions](docs/development/ui-conventions.md#authentication-startup-and-attention-items) and [readability](docs/development/code-readability.md) for the preserved security boundaries and formatting scope.

## Platform overview and Control Panel navigation (2026-11-13)

The BaseTemplate dashboard/tile-hub composition is carried into LlanPharm with its own operation permissions and tenant model. Customer counters are database aggregates behind tenant-view authority; invitation data additionally requires administrator-management authority. Stamp counters reflect the existing Pooled/Isolated model. Former Control Panel tab bookmarks keep working through direct-list redirects. See [UI conventions](docs/development/ui-conventions.md#platform-overview-2026-11-13) for presentation and metric semantics.

## Frontend simplification (2026-10-29)

The supported frontend is the Interactive Server Blazor Web App. UI contracts moved into Blazor feature folders; MAUI, the separate RCL, and mobile CI were removed. Backend API DTOs remain in SharedKernel. Quartz jobs use the version 4 ValueTask/cancellation contract and asynchronous scope disposal. The Shared `Quartz46SchemaCompatibility` migrations upgrade SQL Server and PostgreSQL for Quartz 4.6.2 while preserving queued jobs and triggers.

## IAM and tenant hardening

The local Docker hardening pass replaces role-name authorization with current explicit grants, checks delegation, validates trusted ingress and signed tenant/session boundaries, enforces detached-write ownership, and invalidates pre-reactivation sessions through a persisted cutoff. SQL Server and PostgreSQL regression and migration tests passed. The isolated-stamp lifecycle now includes durable attempts, authenticated completion, destination checks, runtime stamp binding, exclusive ownership, owning-stamp onboarding and a complete deployment workflow. Current local evidence and cloud acceptance gates are in the [completion checklist](docs/architecture/vendor-demo-tenant-completion-checklist.md#local-iam-and-tenancy-hardening--2026-11-09).

## Local migration workflow

The local migration command checks every module context against the selected development database. An explicit `-Apply` upgrades an existing LlanPharm database after all histories and model snapshots pass preflight. See the [local database workflow](docs/development/starter-setup.md#check-and-update-an-existing-local-database).

## GraphQL transport example

Deployment Stamps exposes a parallel GraphQL API through the existing MediatR handlers and platform permission policy. The [GraphQL quickstart](docs/development/deployment-stamp-graphql.md) shows the four operations and their REST equivalents.

## 1. Purpose

LlanPharm is a reusable enterprise .NET solution template for building production-grade systems quickly, designed with a **Production-First Mindset** from the get-go.

The solution is structured as a **Logical Modular Monolith**:
- **Single Deployable Unit:** Simplifies deployment, operations, and hosting costs while the domain is evolving.
- **Bounded Contexts:** Clear separation of concerns (IAM, Workforce, Banking, Shared) with separate database schemas and DbContexts to prevent cross-context table joins.
- **Clean Architecture:** Domain and SharedKernel have no solution project dependencies. Persistence uses Domain, the API composes the backend, and Blazor uses SharedKernel and the HTTP API. See the [project reference graph](docs/architecture/feature-folder-convention.md#dependency-and-persistence-rules).
- **Vertical Slice Structure:** Cross-layer feature folders to maximize readability and reduce code scatteredness.
- **Client Decoupling:** Blazor Web serves as a clean HTTP API client, ensuring the web host requires zero database connectivity or secrets.

---

## 2. Architectural Direction

### 2.1 Core Architecture
The platform implements:
- Bounded Contexts with context-scoped `DbContext` and `IUnitOfWork`.
- CQRS via MediatR (templated) and Mediator.SourceGenerator (compiled).
- Domain Events (in-process) and Integration Events with MassTransit EF Outbox (cross-process).
- Architecture-tests-as-guardrails to block regression in CI/CD.

### 2.2 SaaS Tenancy And Deployment Stamps
LlanPharm is a SaaS-ready template, not a single-client application template. It uses a hybrid deployment-stamp model:

- A tenant is a customer organization, business unit, or client workspace.
- A deployment stamp is an isolated runtime and resource boundary.
- A stamp may host one tenant or a controlled pool of tenants.
- The same container image is deployed repeatedly with different stamp-scoped configuration.
- Infrastructure must be provisioned through Bicep/Terraform-style modules, not portal copy/paste.

This means configuration, Key Vault, database, storage, cache, messaging, and CI/CD decisions must follow the selected stamp model. See `docs/architecture/saas-multitenancy-strategy.md`.

```
                    LP.UI.Blazor
                             │ (JSON over HTTP)
                    ┌────────▼────────┐
                    │     LP.Api      │ (Host Controller Gateway)
                    └────────┬────────┘
        ┌────────────────────┼────────────────────┐
┌───────▼───────┐    ┌───────▼───────┐    ┌───────▼───────┐
│LP.Infrastructure│  │LP.Persistence │    │LP.Application │ (Infrastructure / Data / Logic)
└───────┬───────┘    └───────┬───────┘    └───────┬───────┘
        │                    │                    │
        └────────────────────┼────────────────────┘
                             ▼
                     ┌───────────────┐
                     │   LP.Domain   │ (Core Entities & Business Rules)
                     └───────────────┘
```

### 2.3 Bounded Context Guardrails
To prevent logical modular monoliths from decaying into a "distributed big ball of mud," the following constraints are enforced:
1. **No Cross-DbContext Queries:** Modules can never join tables belonging to another context in SQL.
2. **References by ID Only:** Domain entities in one context (e.g., Banking `Customer`) must refer to entities in another context (e.g., IAM `AppUser`) using IDs, never navigation properties.
3. **Communication via Events:** Cross-context mutations are synchronized asynchronously using Integration Events and the MassTransit Outbox.
4. **Architecture checks:** CI checks project references separately from compiled dependencies. IAM stays independent of downstream product features. Compiled checks restrict cross-context persistence to named workflows documented in the [feature folder convention](docs/architecture/feature-folder-convention.md#dependency-and-persistence-rules).

### 2.4 Feature Folder Convention
Code is organized horizontally by bounded context and vertically by feature:
```text
src/Backend/Application/LP.Application/Features/{BoundedContext}/{Feature}
```
All query records, command records, validators, mapping profiles, and handlers for a given feature slice reside in the same folder. Shared plumbing (observability, caching abstractions, logging, base controllers) lives in root-level directories.

Every public top-level type must live in its own file named after that type. This applies to DTOs, validators, settings POCOs, entities, interfaces, records, enums, and public helper classes. Bundling public types into one file is not allowed because it makes future refactoring and maintenance painful.

---

## 3. Current State

### 3.1 Architecture Work Completed
- **Decoupled Frontend:** Blazor Web App (`LP.UI.Blazor`) restructured as a pure API consumer over HTTP (removes database dependencies, secrets, and MediatR references from the Web UI project).
- **Multi-Context Persistence:** Separate DbContexts (`IamDBContext`, `HrDBContext`, `BankingDBContext`, and `SharedDBContext`) created.
- **Shared Kernel & Validation:** Created `LP.SharedKernel` (DTOs) and `LP.SharedKernel.Validation` (Validators) to share validation logic between Blazor and API clients and backend MediatR behaviors.
- **IAM/Auth Enterprise Baseline:** Auth endpoints expose login, refresh, logout, current-user, permission-based authorization, server-side session tracking, sliding refresh token rotation, MFA enrollment/disable, trusted-device support, inactivity warning/logout, and profile-picture upload through a storage abstraction.
- **Audit Actor Stamping:** Persistence audit fields use the current actor provider where available and fall back to `System` only for background/startup work.
- **Profile Image Storage:** User profile pictures are supported through `IProfilePictureStorage`; local development stores files under API static assets, while Azure Blob/Azurite providers are available behind the same abstraction for cloud and local-platform hardening.
- **Provider-Based Email Delivery:** Production email is no longer SMTP-driven. Local development uses Mailpit capture, while production uses provider API mode (`SendGrid`) through typed `EmailSettings`.
- **Operational API Baseline:** OutputCache, response compression, configurable fixed-window rate limiting, SignalR hub registration, deep health-check endpoints, feature flags, QuestPDF reporting abstraction, and payment gateway abstraction with per-request NoOp/Stripe/M-Pesa provider routing are wired.
- **Architecture Tests:** Guardrails built enforcing that all Queries declare cache strategies and all Banking/HR write commands declare cache invalidation.

### 3.2 Areas That Must Still Be Completed Or Certified
- **Platform Storage Certification:** Profile image storage now supports local, Azurite, and Azure Blob providers behind `IProfilePictureStorage`; Data Protection supports local keys plus Azure Blob/Key Vault configuration. The remaining gate is local build plus Azure configuration smoke once cloud resources are ready.
- **HybridCache Certification:** Query caching and output caching are wired; complete the remaining review for native `GetOrCreateAsync` usage, negative-cache behavior, and Redis-backed multi-node invalidation.
- **MassTransit outbox:** IAM account creation queues its notice in the IAM transaction. The Shared worker remains available for existing queued messages. Local RabbitMQ transport and provider-specific certification details are tracked in the [persistence guide](docs/architecture/persistence-standards.md#transaction-and-delivery-boundaries).
- **Exception And Validation Coverage:** ProblemDetails and frontend parsing are in place, and the UI sanitizes backend failures before displaying them. The remaining gate is validator coverage review for command/request DTOs and tests proving backend validation messages surface cleanly in Blazor.
- **API Security And Lifecycle:** Security headers, configurable rate limiting, CORS, JWT, permission policies, API versioning, response compression, and OutputCache are present. The remaining gate is deprecation policy, throttle response consistency, CSRF stance, and operational tests.
- **Production Migrations:** Build a pipeline using `efbundle` to execute schema changes safely during deployments instead of using `db.Database.Migrate()` on startup.
- **Dynamic Navigation Maturity:** Dynamic menu/catalog management exists; continue tightening permission filtering, tenant/department scope rules, and client-facing administration workflows as feature modules grow.
- **Observability & Health Checks:** Deep health endpoints now cover self, SQL, Redis, profile-image storage, and optional Key Vault probing. Service Bus/RabbitMQ broker health remains transport-smoke dependent.
- [x] **Production Smoke Testing:** Run the full local smoke cycle against Mailpit/provider email, user-secrets, storage, cache, messaging, and Key Vault settings before promoting to Azure deployment work.
- [x] **Local Platform Certification:** Docker Compose now defines RabbitMQ, Redis, Mailpit, and Azurite, with optional SQL Server and Seq. Real RabbitMQ outbox delivery is certified; complete Redis cache behavior smoke before certifying the phase.

---

## 4. Production Hardening Conventions

For a template to be production-ready, it must enforce operational and security standards by design.

### 4.1 Caching Design System
1. **No Cache-Aside with Dummy Factories:** Always pass data-fetching delegates directly to `HybridCache` to preserve stampede protection:
   ```csharp
   // Standard Query Caching Behavior
   return await cache.GetOrCreateAsync(
       key,
       async ct => await next(ct),
       expiration,
       cancellationToken);
   ```
2. **Synchronized L1 Eviction:** Configure `HybridCache` to connect to Redis as the pub/sub backplane. When an instance removes or updates a key, it must broadcast an eviction message to clear L1 caches on other API nodes.
3. **HTTP Output Caching:** Use `AddOutputCache()` in the Web API layer for static, public endpoints (such as `/api/v1/lookups`). This bypasses controllers, DI, and DB layers completely, serving directly from cache at the routing layer.
4. **No Legacy ResponseCaching By Default:** Standardize on OutputCache for server-side API response caching. Add legacy `ResponseCaching` only if a future requirement explicitly needs HTTP header/proxy cache semantics.

### 4.2 Database Operations
1. **Zero Startup Migrations in Production:** Calling `context.Database.Migrate()` on API startup is an anti-pattern. Under load or during scaling, multiple container instances starting up concurrently will attempt to migrate the database simultaneously, causing transaction deadlocks or schema corruption.
   - *Requirement:* Build and publish database migrations via CI/CD using migration bundles (`efbundle`) executed as a release step.
2. **Tenant Isolation:** Enforce tenant scope globally. Every multi-tenant entity must implement `ITenantScoped` with a query filter on the `DbContext` bound to `CurrentTenantId`.

### 4.3 Security & Compliance
1. **Data Protection API Key Storage:** By default, ASP.NET Core stores cryptographic keys (used for cookies, session tokens, and Anti-Forgery tokens) on local disk. In a cloud environment with multiple instances, this causes random decryption errors (invalid session/CSRF tokens) during scaling.
   - *Requirement:* Configure `AddDataProtection()` to store keys in Azure Blob Storage and encrypt them using Azure Key Vault.
2. **Serilog PII Destructuring:** Guard logs against leaking sensitive data (passwords, TOTP secrets, SSNs). Use destructuring policies or ignore rules on logging configurations to strip sensitive payload properties before they hit App Insights or Seq.
3. **CSRF Enforcement:** Explicitly configure Anti-Forgery tokens on the API and Blazor hosts for all state-changing HTTP requests (POST, PUT, DELETE) using cookie authentication.

### 4.4 Observability Event Ranges
EventIds are structured by architectural layer to simplify searching in logs:

| Layer | Range | Purpose |
| --- | --- | --- |
| API | 1000-1999 | Route matching, authentication, controller execution |
| Application | 2000-2999 | CQRS Request pipelines, validation, cache triggers |
| Infrastructure | 3000-3999 | Caching engines, email/SMS gateways, vault secrets |
| Persistence | 4000-4999 | EF Core queries, migrations, Unit of Work |
| Domain | 5000-5999 | Domain events, invariants failures |

---

## 5. Capability Roadmap

```
  ┌──────────────────────────────────────────────────────────┐
  │ PHASE 0 - SaaS Tenancy & Deployment Stamp Model          │
  └──────────────────────────┬───────────────────────────────┘
                             ▼
  ┌──────────────────────────────────────────────────────────┐
  │ PHASE 1 - IAM/Auth Enterprise Baseline                   │
  └──────────────────────────┬───────────────────────────────┘
                             ▼
  ┌──────────────────────────────────────────────────────────┐
  │ PHASE 2 - Platform Storage, Cache, Validation, Messaging │
  └──────────────────────────┬───────────────────────────────┘
                             ▼
  ┌──────────────────────────────────────────────────────────┐
  │ PHASE 3 - API Security & Operational Readiness           │
  └──────────────────────────┬───────────────────────────────┘
                             ▼
  ┌──────────────────────────────────────────────────────────┐
  │ PHASE 4 - CI/CD Pipelines & Azure Deployment             │
  └──────────────────────────┬───────────────────────────────┘
                             ▼
  ┌──────────────────────────────────────────────────────────┐
  │ PHASE 5 - Template Extensibility                         │
  └──────────────────────────┴──────────────────────────┘
```

### Phase 0 - SaaS Tenancy And Deployment Stamp Model
*Goal: certify the tenancy, configuration, and deployment-stamp model before more cloud/provider work is treated as final.*
- [x] **SaaS Model:** Hybrid pooled/isolated deployment stamp strategy is documented.
- [x] **Control Plane Shape:** Define the tenant catalog fields, stamp metadata, and tenant resolution strategy.
- [x] **IaC Shape:** Define reusable stamp modules for Azure Container Apps/App Service, Key Vault, storage, database, Redis, messaging, and observability.
- [x] **Configuration Certification:** Align appsettings, POCOs, user-secrets, Key Vault names, app/ACA environment variables, and non-Azure host variables against the stamp model.
- [x] **Tenant Isolation Tests:** Add tests proving tenant-scoped queries and writes cannot cross tenant boundaries.

### Phase 1 - IAM/Auth Enterprise Baseline
*Goal: certify identity, authentication, authorization, MFA, sessions, and local UI/API smoke testing.*
- [x] **IAM/Auth Baseline:** Login, refresh, logout, server-side sessions, lockout, TOTP MFA, admin MFA enforcement, grant/revoke access, current-user, profile picture upload, and inactivity warning are implemented.
- [x] **Local Smoke Certification:** Complete browser/email smoke testing for login, MFA challenge/setup/disable, grant access email, revoke access, refresh, logout, and session timeout.

### Phase 2 - Platform Storage, Cache, Validation, Messaging
*Goal: harden shared platform services before deployment work.*
- [~] **Harden HybridCacheService:** Query caching is wired; certify `GetOrCreateAsync` behavior and remove any remaining dummy/negative cache paths that can pollute cache state.
- [~] **Enable Redis L1 Eviction Bus:** Redis distributed cache and `IConnectionMultiplexer` registration exist; certify multi-node invalidation behavior explicitly.
- [x] **Add Namespace Dependency Tests:** NetArchTest blocks cross-bounded-context namespace references.
- [x] **Configure Output Caching:** `AddOutputCache`, `UseOutputCache`, and lookup endpoint policies are registered.
- [x] **Response Compression:** ASP.NET Core response compression is registered and controlled by `ResponseCompression` settings.
- [x] **Provider-Based Email Delivery:** Local Mailpit and production SendGrid API modes are registered; personal mailbox SMTP is not a production delivery path.
- [~] **Profile Media Storage:** Local and Azure Blob profile picture providers exist behind `IProfilePictureStorage`; certify Azure settings with real storage.
- [x] **Validation Coverage:** Shared DTO validators and Application write-command validators are being expanded for admin/customer/employee/reference flows.
- [x] **MassTransit/Outbox:** RabbitMQ/Azure Service Bus switching and EF outbox are wired; RabbitMQ publish/consume and health behavior are certified locally, while Azure Service Bus certification remains cloud-dependent.

### Phase 3 - API Security And Operational Readiness
*Goal: Ensure the system can be monitored, scaled, and diagnosed under load.*
- [x] **Deep Health Checks:** Active endpoints cover self, SQL, Redis, profile-image storage, and optional Key Vault secret probing. Broker-specific transport smoke remains separate.
- [x] **Configure ASP.NET Data Protection:** Local file/DPAPI and Azure Blob/Key Vault settings are wired and certified with Azure resources.
- [x] **PII Log Sanitization:** Implement Serilog destructuring policies to mask passwords, MFA codes, and personal identifiers.
- [x] **Correlated Tracing:** OpenTelemetry/Azure Monitor wiring exists; certify trace context propagation across Blazor client HTTP requests -> API gateways -> MediatR pipelines -> EF Core.
- [x] **API Lifecycle:** Define deprecation headers, throttle response consistency, and API security policy tests.

### Phase 4 - CI/CD Pipelines And Deployment
*Goal: establish secure, repeatable deployment guardrails without manual steps, while supporting Azure, non-Azure container hosts, and local Docker smoke deployments.*
- [x] **efbundle Migration Pipeline:** GitHub Actions compiles context-specific EF migration bundles and executes them through OIDC with Azure SQL wake-up retries and temporary runner firewall access. This is verified with a successful Azure migration.
- [x] **Docker Local Platform:** Docker Compose defines RabbitMQ, Redis, Mailpit, Azurite, optional SQL Server, and optional Seq. Add app-host Dockerfiles and local app-compose smoke deployment before marking deployment-local complete.
- [x] **Container Publish Workflow:** API/UI Dockerfiles and GHCR build/publish workflow are added and successfully verified with image pull deployments.
- [x] **Deployment Target Matrix:** Support documented deployment targets: Azure App Service/Container Apps, DigitalOcean/Heroku/generic Docker, and local app-compose.
- [x] **Azure Deployment Workflows:** Wire Blue/Green deployment slot switches for API services in GitHub Actions after Azure subscription/billing is active.

### Phase 5 - Template Extensibility
*Goal: complete reusable extension points without adding product-specific domain features to the template.*
- [x] **Dynamic Permissions-Based Menus:** Implement backend menu/module API that constructs the UI layout based on user permissions, roles, and active feature flags.
- [x] **MudBlazor UI Shell:** Implement responsive theme, layouts, and auth pages in the Shared Razor Class Library (RCL).
- [x] **Feature Flags:** Generic fail-closed feature-flag abstraction is registered with configuration-backed evaluation.
- [x] **SignalR Baseline:** Authenticated notification hub structure and tenant grouping convention are registered.
- [x] **Reporting Baseline:** QuestPDF reporting abstraction is registered without product-specific reports.
- [x] **Payment Gateway Integrations:** `IPaymentGateway` abstraction plus NoOp, Stripe Checkout, M-Pesa STK/query adapters, and per-request provider routing are registered. Remaining certification is real-provider credentials, callback smoke tests, idempotency, reconciliation, and provider-specific operational runbooks.
- [x] **Entra ID SSO:** OIDC scheme and typed configuration are registered. AppUser linking/token issuance callback flow and UI entry point are implemented.
- [x] **Passkeys/WebAuthn:** Add passkey registration/authentication ceremonies, credential storage, browser challenge flow, and recovery policy.

---

## 6. Open Decisions

- **Cookie vs. Hybrid Auth in Blazor:** Should Blazor use pure cookie authentication with backend session matching or access tokens (JWT) stored client-side?
  - *Prod Context:* Cookies are more secure against XSS, but require a reverse proxy or same-site routing. JWTs allow client-side independence.
- **Audit Logging Model:** Should we use EF Core interceptors mapping changes to a central `AuditLogs` table, or push audit events to an asynchronous message broker for external archiving?
- **Module Physical Split Trigger:** At what team or codebase size should folders in `LP.Domain` / `LP.Application` be physically split into individual project assemblies?

---

## 7. Session Onboarding

**Start of Session:**
1. Review this document.
2. Ensure Docker containers for SQL, Redis, and Seq are running locally.
3. Run `scripts/checks.ps1` or run tests locally via Visual Studio to ensure base health.

**End of Session:**
1. Update this roadmap to check off completed capabilities.
2. Run architecture tests to confirm no structural boundaries were broken.
3. Commit using descriptive, outcome-focused messages.

## LlanPharm direction approved 2026-10-06

LlanPharm is the independent, domain-neutral template for future application clones. The implementation inventory and phase gates are in [domain-neutral-refactor-plan.md](docs/architecture/domain-neutral-refactor-plan.md). Historical Customer-reference gates below are pending replacement and must not require Banking/HR retention. Preserve the architecture and platform infrastructure while removing business dependencies in the approved order.

## LlanPharm checkpoint 2026-10-06

Phase 0 is complete: independent private repository, ST identity, independent host secret IDs/ports, deployment pause and disposable rename verification. Phase 1 has started with an independent configured bootstrap administrator; 49 unit tests and 80 architecture tests pass, and API/Web build. Remaining account/domain decoupling is tracked in docs/architecture/domain-neutral-refactor-plan.md. This checkpoint does not certify providers, browser flows, mobile or fresh database migrations.

## Independent account administration checkpoint

Clone setup is self-contained in docs/development/starter-setup.md; no source repository or extraction SHA is required. Create/edit inputs, handlers and account-created events are now business-neutral, with resolved tenant/audit identity and one IAM transaction. Account response/auth mappings, independent activation and remaining business-model removal still require follow-through in the refactor plan.

Verification: API and Blazor builds passed; 62 unit tests (including 13 standalone-account cases) and 80 architecture tests passed. A disposable copy renamed its solution and namespace ST -> CS -> DX, updated prefix metadata and regenerated both host secret identities without ORIGIN.md. Provider/browser certification remains pending.

### Phase 1 checkpoint: neutral account responses and authentication state

- [x] Remove Employee/Customer/Staff identifiers, national ID and HR Gender from account/current-user/admin-list responses.
- [x] Use one backend account mapper for password, OTP, TOTP, passkey, SSO, refresh and administration; correct the previous positional field mismatch.
- [x] Preserve actual email confirmation, MFA enrollment, tenant, session, permissions, roles and private profile-image routing in login/current-user state.
- [x] Remove employee/customer claims and business identity context; retain platform account and tenant identifiers.
- [x] Remove linked-record labels and category filters from account administration.

Intentional contract change: API and clients use the same LlanPharm baseline revision. No persisted columns or migrations changed. Existing token/session lifecycle and authentication checks are retained. Full browser/email/passkey/SSO certification remains pending.

Remaining Phase 1: legacy AppUser fields/factories, employee/customer ID search parameters used by temporary employee administration, access-event contracts and grant/revoke/link handlers, independent activation/invitation, Department scope and neutral catalogs. Banking/HR module removal and fresh provider migrations follow in later phases.

Verification for neutral authentication: API and Blazor builds passed; full unit suite 74/74, architecture suite 80/80 and whitespace checks passed. Twelve new mapping/claims/current-user cases cover distinct identity fields, neutral wire shape, platform permissions/session/tenant/MFA state and private image routes. Existing analyzer/package warnings remain. Browser authentication ceremonies and fresh migration certification are pending.

### Phase 1 checkpoint: independent account access lifecycle

- [x] Add activation by IAM account ID through the API, typed client and account actions; use users.edit permission for activation and users.deactivate for deactivation.
- [x] Require a resolved matching tenant and a non-deleted account for both operations.
- [x] Preserve password, email verification and memberships when activating; set the existing password-change flag and rotate the security stamp. Repeated activation preserves active sessions and lifecycle audit.
- [x] Atomically deactivate the account, rotate its security stamp, terminate sessions and revoke refresh tokens. Clean stale access even when the account is already inactive without replacing its original deactivation actor.
- [x] Use account/tenant/actor access-event contracts without Employee/Customer links and dispatch them before transaction commit.
- [x] Validate the signed JWT session claim ahead of client headers; revoked API sessions return 401 without cookie sign-out.

Verification: API and Blazor builds passed; unit suite 91/91, architecture suite 80/80, JSON parsing and whitespace checks passed. Seventeen new tests cover lifecycle/credential preservation, tenant/deleted-account rejection, Identity/event failure rollback, session/token cleanup, endpoint permission requirements and revoked/valid bearer sessions. Existing analyzer/package warnings remain.

Remaining Phase 1: invitation/email-confirmation delivery and browser certification, legacy AppUser fields/factories, employee/customer ID search bridge and employee grant/revoke/link handlers, Department scope and neutral catalogs. No invitation was sent, no passwords were emailed or reset by the new activation flow, and no schema or migration changed. Banking/HR removal and fresh provider migration certification remain later phases.

## UI first pass (2026-10-29)

Simplified sidebar branding, moved name-only account actions into both shell headers, removed dashboard filler, and unified authentication pages around a compact centred card. Alternate sign-in options share a three-column icon row. Google is disabled pending a backend integration. Release Blazor compilation passes; browser and provider authentication acceptance remain unverified.

## Menu administration cleanup (2026-10-29)

Create/Edit Menu now uses a compact layout, searchable Page, and multi-selection Roles/Permissions chips. Hidden technical fields retain existing data. Added validated primitive-collection persistence, any-role/all-permissions navigation filtering, role-sensitive cache keys, and both provider migrations. Local SQL Server ST received the additive migration; PostgreSQL deployment and signed-in visual acceptance remain separate.

## Control Panel and module lifecycle (2026-10-29)

Implemented tabbed Deployment Stamps/Tenants/Modules tables, grouped/pinned sidebar navigation, Payments as an independent module, and module Disable/Enable/Retire actions. Verification and boundaries are recorded in docs/architecture/vendor-demo-tenant-experience-plan.md.


## Vendor/demo/customer hierarchy completion (2026-10-30)

Catalogue, tenant overrides, dependency/flag policy, shared workspace initialization, invitation/MFA onboarding and approved managed support are implemented. Current source and acceptance evidence: [completion checklist](docs/architecture/vendor-demo-tenant-completion-checklist.md) and [experience plan](docs/architecture/vendor-demo-tenant-experience-plan.md). The final browser scope and regression evidence are recorded there, including the manual customer-credential boundary. External billing/providers, messaging transport and actual isolated cloud rollout remain separate certifications.

KYC evidence now has workspace-scoped private originals, platform and secure-link client uploads, append-only review feedback, revocation/expiry and provider migrations. Configuration and acceptance scope are recorded in [KYC documents](docs/development/kyc-documents.md).

## Onboarding documentation and platform IAM acceptance (2026-11-11)

The [customer journey](docs/architecture/tenant-onboarding-journey.md) separates implemented onboarding from proposed public trial intake, trial timing and later automation. [Paperless KYC](docs/architecture/kyc-paperless-and-automation.md) defines hybrid evidence and proposed client/staff flags; runtime forms and flags remain pending. [Verification and retention](docs/development/kyc-verification-and-retention-closure.md) now have explicit implementation and acceptance criteria. Platform role/password/MFA acceptance is tracked separately from tenant isolation and from manual browser evidence.

Platform IAM acceptance completed locally on 2026-11-12: [matrix and browser evidence](docs/development/platform-iam-acceptance.md). Real password/MFA role cases passed 11/11; regression passed 190 unit, 74 architecture and 64 integration tests with one existing transport skip. Fixed custom-role staff MFA enrollment guidance, reserved-role claim issuance consistency, and missing Blazor KYC policy registration. Platform operation permission granularity remains an explicit design limitation; paperless forms/flags and processing/retention are documented plans.

### 2026-11-12 — Granular platform authority and enabled KYC retention

This supersedes the earlier coarse-permission and unconfigured-retention checkpoint.

- [x] Retire `control_plane.manage` at runtime and migrate trusted legacy staff to explicit operation grants for both database providers. Preserve LlanPharm's direct reserved grants and tenant/stamp/IAM model.
- [x] Apply independent view/write/KYC/support/Demo permissions to REST, GraphQL and native Blazor policies; keep KYC-only and tenant-reader screens usable. Project verified MFA proof into the Blazor identity.
- [x] Ship enabled general-business retention: relationship end +24 calendar months, unsuccessful closure 90 days, unfinished inactivity 30 days, recovery 30 days, orphan grace 7 days and indefinite holds reviewed every 90 days.
- [x] Add versioned policy amendment, explicit case adoption, hold/release/review, reasoned closure and recoverable restoration UI.
- [x] Persist deletion leases/retries and upload reservations; reconcile bounded orphan pages and retry durable intents independently of current blob listings. Verify provider absence before reporting erasure; preserve independent private erasure receipts across database restores.
- [x] Block erased evidence collection/download/approval/reactivation, redact private notes and references, and keep KYC bodies out of request logs.
- [x] Verify 202 unit, 74 architecture and 70 integration cases, with one existing transport skip, plus affected MFA/retention regression and four synthetic password/MFA browser profiles. Apply the additive local migrations after a verified backup.
- [ ] Cloud provider/RBAC/version/snapshot/soft-delete/backup/restore certification remains pending under the user's local-Docker scope. Paperless runtime/flags and automated authenticity verification remain separate documented capabilities.

References: [platform IAM acceptance](docs/development/platform-iam-acceptance.md), [retention policy and operations](docs/development/kyc-retention-policy.md), [onboarding journey](docs/architecture/tenant-onboarding-journey.md).

Final local runtime check: API readiness Healthy/200, Blazor sign-in shell 200, all three contexts at zero pending migrations, default policy values confirmed in the working ST database, Docker apps refreshed and disposable acceptance resources removed. Source remains uncommitted; no cloud sign-off is asserted.

### Document-specific KYC collection — 2026-11-12

Replace the generic file picker with one upload per configured document type on both platform and client pages. A shared repeater supports additional files and a named Other option. Store stable keys separately from captured labels, filter/query by type, preserve legacy labels and include SQL Server/PostgreSQL upgrade migrations. The API catalogue is configurable for future documents without schema changes. KYC approval, IAM, submission scopes and retention protections remain enforced. Verification results are recorded in docs/development/kyc-documents.md.

KYC layout follow-up: responsive three-column collection on both channels, wide client submission, uploads-first link placement and case tabs for collection versus document review/decision. Preserve unsent selections across tabs and verify desktop/mobile behavior.

### Administration UI consistency — 2026-11-12

Apply the Access Catalog card/header/tab/filter/table/pager composition across administration. Move Control Panel create actions into its header, remove embedded repeated titles, modernize Admin Center as permission-filtered icon links, retire template-only navigation through redirects and use a restrained shared MudProviderHost/CSS palette. Document the canonical pattern in docs/development/ui-conventions.md. Preserve IAM, tenant, KYC and support behavior.


### 2026-11-14 — Tenant admission and private KYC file safety

- [x] Align ordinary account creation with tenant-scoped invitation identities; retain deleted identity reservations and enforce unique tenant-normalized emails.
- [x] Serialize Identity admission/restoration with SQL Server/PostgreSQL transaction-owned tenant locks; count human seats explicitly and preserve trusted proxy kinds.
- [x] Quarantine new/legacy evidence until real ClamAV checks its exact original bytes; implement durable leases/retry/freshness, reviewer status/rescan, clean-only acceptance/download and initial KYC approval gates.
- [x] Preserve erasure-ledger/retention ownership and restrict central scan processing to platform-owning runtimes.
- [x] Verify 232 unit, 74 architecture and 93 distinct integration checks, including real RabbitMQ and scanner acceptance. Verify a renamed disposable downstream copy (API/UI builds and 74 architecture checks).
- [x] Back up and upgrade the existing local database through the guarded workflow; all three context histories have zero pending migrations.
- [x] Finish updated local Linux image rollout, anonymous authorization gates and health/backlog checks. API/UI/scanner are running and all context histories are current.

Details and limits: local closure record. Changes remain local and uncommitted; cloud/dedicated deployment sign-off and automated authenticity verification remain separate.


### 2026-11-14 - Owner-operated two-tenant acceptance preparation

- [x] Prepare a proposed six-operator platform roster, three identities per tenant, two fictional customer document sets and an editable 40-check manual workbook. All business results remain NOT RUN.
- [x] Render/review 12 synthetic PDFs and verify local scanner outcomes (11 Clean; one deliberately encrypted Blocked).
- [ ] Implement protected, audited platform-staff membership/access-profile administration. Ordinary IAM delegation correctly refuses reserved platform grants; a role label cannot replace explicit staff identity.
- [ ] Create the proposed operators through the product, then perform two real pooled onboarding runs and subsequent tenant/isolation/support/revocation checks.

Guide: [owner operator checklist](docs/development/operator-acceptance-two-tenants.md). Preparing fixtures did not create live accounts, roles, grants or tenants. Application code and live configuration were unchanged.

### Platform operator acceptance follow-through (2026-11-14)

- Implement protected platform staff administration, conservative two-provider upgrade, invitations, mandatory MFA, audited direct grants and last-manager protection.
- Verify through real JWT/MFA integration tests and local Docker product workflows; record actual outcomes separately from the independent operator run pack.
- Onboard two synthetic customers on the same pooled stamp and exercise tenant IAM and cross-customer denials. Cloud and dedicated-runtime certification remain separate.

## Local operator acceptance (2026-11-15)

Protected, audited platform staff administration and nine local QA operators are implemented. Two pooled customers completed KYC, invitations, MFA and limited-member setup through real product operations. Cache execution context, permission navigation/projection, proxy identity boundaries and sanitized workspace denials were corrected during acceptance. See results and remaining boundaries. Catalogued business settings/reset, deferred provider checks and cloud/dedicated/recovery certification remain separate.

## Product delivery tracking consolidation - 1 December 2026

[09](docs/planning/09-Delivery-and-Decisions.md#current-delivery-checklist) owns the visible M1-M19 product checklist and next M7 acceptance plan; [08](docs/planning/08-Verification-and-Traceability.md#traceability-matrix) assigns current evidence and remaining work to every SRS ID. Update both affected records when a slice starts or finishes. Checked implementation slices do not close broader delivery stages or full SRS acceptance. This is a documentation change; no new runtime capability or professional policy approval is asserted.
