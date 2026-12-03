# Chain, branch and till enrollment

Date: 29 November 2026. Implementation milestone 2.

## Delivered scope

The existing SaaS tenant is the pharmacy chain. Operations is a new tenant-filtered bounded context with its own PostgreSQL schema, migration history and Unit of Work. It owns branches, registered tills and enrollment audit records. IAM remains independent of pharmacy entities.

The connected management portal exposes **Admin Center > Branches & Tills** at `/admin/branches`. Explicit permissions are `branches.view`, `branches.manage` and `tills.manage`. These are chain-wide administrative grants, not branch-staff grants. Every management endpoint additionally requires current MFA enrollment and an MFA-proven session, independently of the role name. The management page guides users to account security when that proof is missing. A Chain Administrator role template groups the three permissions. It is available through existing permission-controlled role-template administration; the change does not automatically promote existing staff. Core owns this initial setup capability, avoiding a new commercial entitlement before the commercial policy is agreed.

Administrators create branches with a chain-unique normalized code, issue a pairing code for a named till in an active branch, inspect registration status and recent audit events, revoke an invitation or registered till, and deactivate a branch. Revocation and branch deactivation are terminal in this slice. Branch/device identities remain available to ownership and recovery checks instead of being hidden behind soft-delete filters. Enrollment audit is append-only through the application. These three entities are narrow soft-delete exceptions; no delete API exists. The tables show at most 100 branches, 100 tills per branch and the latest 100 audit records; full search/pagination remains a later management improvement.

The till PWA accepts the administrator's code while online. It generates a P-256 key pair with a non-exportable private key and persists that key and a stable installation identifier in IndexedDB before the first network attempt. It signs a versioned message binding the chain, device, installation and pairing secret. The server validates the proof, active resolved workspace, stored branch and invitation ownership. The receipt and local installation binding commit together in IndexedDB. No patient, stock or transaction dataset is downloaded by enrollment.

Management list and audit queries explicitly bypass caching so registration, revocation and expiry status is current.

## Pairing and concurrency contract

- The code consists of tenant ID, reserved device ID and a cryptographically random 256-bit secret. Identifiers are routing/context data; the secret and possession proof supply pairing authority.
- Invitations expire after 15 minutes if unused. Only SHA-256 of the secret is stored server-side. The plaintext is returned to the authorized administrator once and is neither a URL parameter nor persisted browser form state.
- The anonymous pairing endpoint is POST `/api/v1/operations/pairing`. It requires the active, host/stamp-validated `X-Tenant-Id` selector and applies the existing AuthPolicy rate limit and a 4 KiB request limit. Pairing bodies are excluded from debug request-body logging.
- Tenant, branch and device come from the persisted invitation and resolved context. A submitted installation ID never grants tenant or branch access.
- Every mutation takes one consistently ordered PostgreSQL transaction-owned advisory lock per tenant. This deliberately coarse lock is suitable for low-volume setup, and avoids races among redemption, revocation and branch deactivation. It is not a checkout lock.
- Two distinct installations racing for a code produce one winner. An installation cannot bind a second device even after revocation. Database uniqueness and a composite tenant/branch foreign key back up the application checks.
- A retry signed by the original key for the same installation returns the original receipt without another enrollment event, including after the initial deadline once enrollment has committed. Revocation or branch deactivation blocks that retry. PostgreSQL timestamp precision is normalized before the first receipt to keep retries identical.
- Administrator branch creation and invitation issuance disable automatic transport retries. If an issuance response is lost, refresh the list, revoke the uncertain pending invitation and issue a new one. The server does not retain a recoverable plaintext pairing secret.
- A lost till response or local receipt-write failure can be retried in the same browser profile with the same code. Keep that profile and its key. No reset, key export, epoch replacement or automatic stock surrender is provided.

The installation UUID is the initial epoch. A future recovery workflow must fence the original registration and reconcile outstanding authority before replacing it. Re-registering is not recovery.

## Run the flow

Apply additive migrations to the intended development database with the existing configuration and secrets. Never run these against an unrelated database:

```powershell
dotnet ef database update -c IamPostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
dotnet ef database update -c ControlPlanePostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
dotnet ef database update -c OperationsPostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
```

`OperationsConnection` optionally overrides `DefaultConnection`. Its runtime uses the existing tenant connection interceptor for isolated stamps. The context has `__EFMigrationsHistory_Operations`. Local setup, isolated provisioning, Azure/non-Azure migration bundles and destination schema/ownership verification include Operations. Deployments still honor their existing gates; none was performed by this milestone.

Publish the till client:

```powershell
dotnet publish src/Frontend/Web/LP.UI.Till/LP.UI.Till.csproj -c Release -o artifacts/till
```

For same-origin pairing, configure the **API host** with `TillHosting:Enabled=true` and `TillHosting:PublishedPath` pointing to the absolute `artifacts/till/wwwroot` directory, then launch the API and management portal from Visual Studio. Configuration belongs in that API's user-secrets locally. On a deployment, publish/copy the client to the configured directory before enabling hosting. The default is disabled; no local secrets or running application infrastructure were modified here. The development Scalar UI remains reachable at `/scalar/v1`; when hosting is enabled the API origin root serves the till instead of redirecting there.

Optional hosting serves only published public client assets and the root page; unknown API routes retain their API status. The till shell receives its own CSP allowing same-origin modules, inline generated import maps and WebAssembly compilation (`wasm-unsafe-eval`). API responses retain the existing API security policy. HTTPS is required except browser-trusted loopback development. The standalone PWA can also be hosted behind an explicitly configured same-origin `/api` reverse proxy. The pairing destination is never taken from the user-entered code.

Use an active approved chain tenant and a human administrator admitted through the existing IAM/MFA onboarding. Grant the named chain permissions through existing authorization controls, create a branch, issue a code, and enter it at the till origin root. The readiness screen shows the saved branch/till registration and continues to display it offline. That display does not claim that cloud access is currently active.

## Verification

Implementation and local verification are complete. Evidence is under ignored `tmp/verification/enrollment` and `tmp/verification`.

| Check | Result |
| --- | --- |
| Final full solution Release build | Passed, zero errors; final incremental run had zero emitted warnings, while existing baseline warnings remain in clean builds |
| Unit suite | 302 passed, zero skipped |
| Architecture suite | 68 passed, zero skipped, including four context migration snapshots and new enrollment boundary guards |
| Scoped PostgreSQL/API/readiness/browser integration suite | 9 passed, zero skipped |
| Strengthened browser acceptance after actual Edge process restart | 1 case passed again, zero skipped; original non-exportable key and installation survived the restart after a lost committed response |
| Published IndexedDB/offline browser storage suite | 14 passed, zero skipped |
| Package policy | Passed: 14 projects, 86 central versions |
| Source formatting and modified PowerShell parsing | Passed for the focused implementation scopes and both modified setup/provisioning scripts |
| Visual review | Published registered-till screen inspected online/offline at 1280 pixels; screenshots retained locally |

The Windows file-lock failure encountered when a rebuild overlapped a running test host was cleared by completing the test and then rebuilding sequentially. The final build passed. Earlier timestamp-precision and input-event failures were corrected and their affected acceptance tests passed. No remote CI result is implied.

The PostgreSQL API suite exercises 401/403, cross-tenant reads/writes, normalized branch-code uniqueness, validation, key binding, identical receipt retry, secret hashing, audit attribution, competing redemptions, malformed proof, expiry, wrong workspace, revocation, deactivated branches, reused installations and the tenant-write fence. The API fixture applies the actual Operations migration twice to verify repeat application is a no-op. Destination-readiness tests require Operations migrations before approving a database and preserve existing migration/cutover checks.

Browser acceptance uses the published PWA and the actual ASP.NET hosting/security-header middleware. A temporary test-only loopback bridge forwards pairing to the real API test host and PostgreSQL; no simulated pairing response is used. Administrator fixture requests use the existing test authentication scheme. The browser loses a response after the server commits, restarts its actual process using an isolated synthetic persistent profile, retries using the same installation/key, verifies that its private key cannot be exported, and reloads offline with its saved registration. Synthetic browser profiles stay in ignored temporary output and are excluded from CI screenshot uploads. This does not constitute human password/MFA acceptance of the management screen.

Run the acceptance prerequisites from [offline till foundation](offline-till-foundation.md), then:

```powershell
dotnet test tests/LP.Tests.Integration/LP.Tests.Integration.csproj -c Release --filter 'FullyQualifiedName~OperationsTenantIsolationTests|FullyQualifiedName~TenantDatabasePostgreSqlReadinessTests'
```

Node and the pinned Playwright/browser must be installed for the BrowserAcceptance case. `LLANPHARM_NODE` can select a Node executable; the existing `LLANPHARM_NODE_MODULES` and `LLANPHARM_BROWSER_CHANNEL` switches are supported. Docker must be available. Ordinary backend CI excludes the BrowserAcceptance category; till CI publishes and runs that category with real PostgreSQL plus the browser storage suite.

## Requirements and remaining boundaries

This slice implements initial online enrollment (SRS-TEN-04), tenant isolation for these new operations (part of SRS-TEN-01), explicit chain administration (part of SRS-TEN-02) and enrollment audit (part of SRS-SEC-05). It does not close those broader requirements globally. Branch-scoped staff access, legal-entity ownership (SRS-TEN-03), offline staff authorization and full retirement/recovery (SRS-TEN-06) remain subsequent workflows.

Registration does not issue API bearer tokens or authorize checkout, stock consumption, prescriptions or sync. The saved receipt is display/binding data, not an offline permission grant. Every future device endpoint must validate its own fresh proof and the live registration, tenant and branch state. Non-exportable browser keys do not protect against an unlocked compromised browser or privileged profile rollback. A disconnected till cannot observe immediate server revocation.

No existing developer/production database was updated, no remote CI or deployment was run, no real patient data was used and no human management-portal acceptance was claimed. The next product milestone is legal ownership, catalog and stock foundations, followed by signed bounded stock/clinical authority before real offline sales.


The subsequent [legal ownership, catalog and stock foundation milestone](catalog-stock-foundation.md) is now implemented and locally verified. Its scope and remaining boundaries supersede the next-milestone pointer in this historical enrollment record.
