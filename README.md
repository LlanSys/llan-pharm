# LlanPharm

LlanPharm is a multi-tenant pharmacy chain application with multiple branches and independently operating offline tills. Windows web and installed PWA operation is the first till target. Mobile apps and customer ordering are deferred.

## Current implementation

The renamed PostgreSQL-only StarterTemplate foundation is present. The first product slice adds a separate offline-capable Blazor WebAssembly client with a real device-storage readiness screen and tested local transaction primitives. Secure initial branch/till enrollment now includes a management screen, permission-protected APIs, browser key proof, revocation and PostgreSQL persistence. Legal ownership, reviewed catalog/packs, opening-stock import, quantity ledgers and same-owner transfer custody are now implemented in the connected portal. Signed stock budgets now reserve finite units for fixed working windows up to 12 hours, with device-proof delivery and verified offline caching. Expired/revoked budgets remain held until reconciliation. A till can now freeze and return unused version-1 budgets through an MFA-authorized manager, with a retained signed receipt and recovery after a lost response. Separate inventory-consumption shifts now support branch-assigned staff keys, encrypted local reauthentication, durable signed offline entries, idempotent cloud quantity movements and final-watermark settlement. Expiry/revocation alone releases no reservation. Kenya is the confirmed pilot market. M7 adds reviewed professional credentials, branch duties/premises, independently approved policy versions and live professional eligibility checks in the connected portal. Actual pilot professional review is still required. M8.1 adds connected patient registration, duplicate merging with retained history and branch-specific prescription intake drafts. Clinical dispensing, production checkout, finance/payment synchronization and pharmacy accounting remain later milestones.

- [Follow delivery progress: completed milestones, remaining work and next acceptance checklist](docs/planning/09-Delivery-and-Decisions.md#current-delivery-checklist)
- [Requirement-by-requirement evidence and remaining gates](docs/planning/08-Verification-and-Traceability.md#traceability-matrix)
- [Requirements and design pack](docs/planning/README.md)
- [Offline storage evidence and limits](docs/development/offline-till-foundation.md)
- [Branch/till enrollment and run instructions](docs/development/branch-till-enrollment.md)
- [Catalog and stock foundation scope, verification and run instructions](docs/development/catalog-stock-foundation.md)
- [Signed allocations, 12-hour windows and verification](docs/development/signed-stock-allocations.md)
- [Unused budget returns, manager workflow and verification](docs/development/unused-stock-budget-returns.md)
- [Offline staff authorization and consumption reconciliation](docs/development/offline-staff-and-consumption.md)
- [Prescription safety history and diagnosis provenance](docs/development/prescription-safety.md)
- [Private prescription attachments and scan status](docs/development/prescription-evidence.md)
- [Patient identity, duplicate merges and prescription intake](docs/development/clinical-intake.md)
- [Structured prescription regimens and reviewed labels](docs/development/prescription-regimens.md)
- [Connected prescription release decisions](docs/development/prescription-release.md)
- [Reviewed pack conversions and retirement](docs/development/reviewed-pack-lifecycle.md)
- [Batch recall and till stock selection](docs/development/batch-recall-and-fefo.md)
- [Reviewed product lifecycle and container policies](docs/development/catalog-product-lifecycle.md)
- [Kenya professional policy, branch authority and review inputs](docs/development/professional-branch-authority.md)
- [Delivery stages and decisions](docs/planning/09-Delivery-and-Decisions.md)
- [Clone provenance and acceptance record](docs/development/llanpharm-clone-record.md)

## Applications

| Application | Purpose |
| --- | --- |
| LP.Api | Permission-protected backend and retained platform capabilities |
| LP.UI.Blazor | Connected management portal using Interactive Server rendering |
| LP.UI.Till | Blazor WebAssembly PWA for independent client execution |

The cloud solution retains the verified .NET 10 template baseline and centralized package policy. The latest-runtime compatibility decision is tracked as DEC 16. MassTransit remains on the approved 8.x pin.

## Build

```powershell
dotnet restore LlanPharm.slnx -p:CI=true
dotnet build LlanPharm.slnx -c Release --no-restore -p:UseSharedCompilation=false
dotnet test tests/LP.Tests.Unit/LP.Tests.Unit.csproj -c Release --no-build
dotnet test tests/LP.Tests.Architecture/LP.Tests.Architecture.csproj -c Release --no-build
```

For offline browser verification, follow the [till instructions](docs/development/offline-till-foundation.md). Use a published build; the development service worker deliberately does not cache the application.

## Local platform

Use the retained [setup guidance](docs/development/starter-setup.md) and [downstream checklist](docs/development/downstream-configuration-checklist.md). The clone has independent host secret IDs and allocated API/management ports. Configure its own user-secrets and database; do not copy another application's credentials or data.

Use the local endpoint audit before starting Docker infrastructure. Run application hosts from Visual Studio. Keep real payment, fiscal, messaging, identity-provider and cloud deployment verification separate from local builds and synthetic tests.

## Architecture

Use Clean Architecture boundaries and context-owned vertical slices within a modular monolith. Product features consume IAM through stable identifiers and contracts. The offline client does not reference backend projects or carry cloud credentials. The local journal and cloud database have separate ownership and synchronization contracts.

Read [AGENTS.md](AGENTS.md) and the current requirements before changing code. The inherited template roadmap is historical platform guidance; the LlanPharm delivery plan controls product scope.
