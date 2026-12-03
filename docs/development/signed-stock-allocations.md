# Signed stock allocations

30 November 2026. Implementation milestone 4. Implementation and local verification complete.

## Delivered boundary and decisions

The owner confirmed **12 hours per working shift** and explicitly approved the reviewed API/reservation boundary. Each enrolled till can receive finite stock budgets bound to its tenant, legal owner, branch, installation and registered key. This milestone does not enable sales, dispensing, staff offline login, clinical approval or synchronization of completed transactions.

A window begins online, lasts between one and 720 minutes and has an immutable deadline. Grants issued later inherit that deadline; refreshing or allocating again cannot slide it. One unresolved window is allowed per till, including after expiry. A window that never issued any allocation can close with an audit reason. Issued authority requires future durable consumption settlement before closure or reuse.

Every issued allocation remains held through expiry, revocation, device retirement, missed delivery or local cache deletion. These events do not prove how much stock a disconnected device used. There is no surrender, manual quantity release or replacement-window shortcut in this slice. This deliberately reduces availability until the reconciliation workflow exists.

The existing Operations bounded context owns allocations, physical balances and stock movements. Issuance checks the balance against its movement ledger and subtracts all retained allocations before reserving more. Grants require an active, legally owned branch, current enrolled till, Available location, approved product and eligible batch throughout the remaining window in the branch's business time zone. Quarantine and other branches cannot supply that till's budget.

Transfers can issue only unallocated units. Count adjustments affecting allocated batches cannot post while authority is unresolved. Branch deactivation refuses unresolved windows. Reconciliation displays physical projection, ledger quantity, reserved quantity and unallocated quantity separately. No physical movement is posted merely to reserve a budget.

All writes, current device verification and signed delivery use the existing transaction-owned tenant advisory lock. This gives allocation, stock mutations and device revocation a consistent order without an N+1 query path. The coarse lock is suitable for the present administration slice; high-throughput checkout needs its own measured contention design. Byte concurrency tokens, tenant filters and composite tenant foreign keys remain in effect.

## API and management

The connected Catalog & Stock page adds **Till Allocations**. Management endpoints are under `/api/v1/operations/stock/authority`, require Core entitlement and the ChainAdministration MFA policy, and use `stock.view` for reads or `stock.allocate` for changes. Operators can open a shift, issue base-unit quantities, revoke allocations and close unused shifts. Reference lists and allocation journals are bounded pages of 50. Exact operation replay returns the original result; changed content or cross-workflow operation-ID reuse fails.

Chain Administrator role template version 3 adds `stock.allocate`. Existing staff are not automatically promoted; use the existing permission/role administration workflow. No branch staff or professional dispensing policy is inferred from this grant.

The two public read-only POST routes are `/api/v1/operations/stock-allocations/challenge` and `/download`. Both require a host/stamp-validated tenant selector, AuthPolicy rate limiting, no-store responses and a 4 KiB request limit. Challenge returns no stock data. It is a two-minute Data Protection packet bound to tenant, device, installation, requested page and a random nonce. Download also verifies possession of the current enrolled P-256 installation key, current enrollment/branch state and own-device allocation scope. A replay can read the same bounded projection during the challenge lifetime; it cannot mutate a budget or grant staff authority.

The existing AuthPolicy is intentionally retained. Its configured limits apply before device proof and can be shared by tills behind a NAT; pilot concurrency and a separate device-delivery policy remain capacity review work. Transient throttling retains cached evidence.

## Signatures, keys and cache

Payloads use version 1, purpose `stock-budget-only` and policy `pilot-12h-v1`. The persisted envelope contains a key identifier, exact UTF-8 System.Text.Json payload bytes encoded as base64, and a raw P1363 ES256 signature. The delivery envelope is also signed and binds request hash, tenant/branch/device/installation, page, current state and server UTC. Delivery states distinguish Issued, ExpiredHeld, RevokedHeld and RestrictedHeld. This is not an IAM bearer token.

`StockAuthority` is disabled by default in API configuration. Enabling it requires a unique key identifier and a separate P-256 PKCS#8 private key, base64 encoded. Use local API user-secrets or the owning deployment stamp's secret store. Never reuse the IAM signing key, copy another application's key or commit generated private material. All replicas of one stamp must use the same active key configuration and shared, durable Data Protection key ring.

For rotation, use a new KeyId and retain prior SPKI public keys, base64 encoded, in `StockAuthority:VerificationKeys`. Keep historical verification keys while their immutable budgets require verification. Reusing a key identifier for different material fails configuration or pinned client verification. Missing historical public keys deny delivery rather than rewriting retained budgets. Rotation is not instant revocation of an offline device.

The till uses its existing non-exportable WebCrypto device key. It verifies exact signed bytes, installation/key fingerprint, quantities, policy and deadline before caching. It pins key identifiers and retains signed pages separately from consumable journal grants. The local sale primitive cannot spend these budgets. Initial/new public keys come from the same-origin TLS API; this is not independent protection from a compromised server or privileged browser profile.

Cached reads reverify signatures and scope. A signed server-time anchor and persisted observed clock watermark detect ordinary backwards clock movement and expiry across reloads. They do not defeat privileged snapshot rollback. Known server denial blocks the cached view without erasing evidence; outages, throttling and temporary server failures preserve it. Cached information cannot receive instant recalls or revocations while disconnected. Staff authorization, accepted freshness and recovery fencing remain prerequisites for checkout.

## Migrations and execution

Three PostgreSQL migrations named SignedStockAllocations cover Operations tables/constraints, IAM permission seed and the ControlPlane catalogue/role-template revision. Operations adds StockAuthorityWindow, StockAllocation and the tenant/till alternate key. Upgrade retains existing stock and devices. Down removes allocation facts and is not a business rollback. Use the normal reviewed backup/migration process.

Migrations are generated locally; application and production databases have not been updated. Isolated provisioning already includes Operations from the enrollment milestone. Apply to the intended database only with its own configuration and normal migration workflow. Keep signing disabled while applying migrations and deploying all API consumers. Enable issuance only after every consumer enforces allocation holds. Rolling back to code that ignores existing holds is unsafe; fence writes and use reviewed reconciliation/recovery instead. Database Down is not a business rollback.

## Verification

| Check | Result |
| --- | --- |
| Full solution Release build | Passed, zero errors; non-failing analyzer warnings remain |
| Unit suite | 316 passed, zero skipped |
| Architecture suite | 71 passed, zero skipped, including all four model snapshots and device API guardrails |
| Scoped PostgreSQL/API/migration/browser suite | 30 passed, zero skipped |
| Final management component rerun | One passed after the native button-state correction |
| Edge module and storage regressions | 19 passed, zero skipped |
| Source formatting | Focused native formatting passed; final layout check covers 81 handwritten files |
| Package policy | Passed: 14 projects, 86 central versions |
| Layout inspection | Seven actual rendered management panels at 1440 and 390 pixels, no page-wide overflow; allocation refresh enabled after loading |

The 30-case suite includes competing stock reservations, exact replay and changed-content rejection, cross-workflow operation-ID collisions, tenant/permission/MFA and legal/storage scope, signing-disabled behavior, two-minute proof expiry, fixed 12-hour expiry, retained revoked/expired stock, transfer/count fences, 50-plus-one pagination and configured HTTP 429 throttling. Existing physical-stock regressions verify both zero and positive held quantities. Functional tests share a TestServer address and use a test-only AuthPolicy budget of 1000; the separate throttling case explicitly sets one request and verifies denial. Production policy defaults are unchanged.

Operations applies its actual migration chain twice in the disposable API fixture. Two additional migration cases verify fresh/upgrade and repeat application for IAM, ControlPlane and Shared. The schema changes were reviewed as additive; Down removes retained allocation facts. This is not a production database upgrade or restore rehearsal.

The published till acceptance uses the actual API and .NET signer, not a mocked delivery response: Edge enrolls a browser key, downloads a budget, verifies it, closes the browser, restarts offline and reads the same signed evidence. It also checks that the key cannot be exported and that the budget was not added to consumable journal grants. Existing real-browser enrollment retry/lost-response acceptance remains green. Five additional module cases cover tampering, key replacement, clock rollback, expiry, transient failure and explicit denial, alongside 14 storage cases. Component rendering uses actual API fixture data and a synthetic authenticated session; human sign-in/MFA browser acceptance remains separate.

Evidence is under ignored `tmp/verification/authority` and `tmp/authority-*.log`. Screenshots include signed-allocation-online.png, signed-allocation-offline.png and allocation-management-1440/390.png. The temporary proposed-runtime-boundary.patch was the inert approval artifact; its reviewed changes were applied after explicit owner approval. Disposable databases and generated synthetic keys do not use customer or patient data. No application database or production deployment was changed.

Run with .NET 10, Docker, Node and the pinned browser dependencies available:

```powershell
dotnet build LlanPharm.slnx -c Release --no-restore -p:UseSharedCompilation=false
dotnet test tests/LP.Tests.Unit/LP.Tests.Unit.csproj -c Release --no-build
dotnet test tests/LP.Tests.Architecture/LP.Tests.Architecture.csproj -c Release --no-build
dotnet publish src/Frontend/Web/LP.UI.Till/LP.UI.Till.csproj -c Release -o artifacts/till
npm ci --ignore-scripts --prefix tests/LP.Tests.Browser
# Install Chromium through the pinned Playwright CLI, or select installed Edge using LLANPHARM_BROWSER_CHANNEL=msedge.
npm test --prefix tests/LP.Tests.Browser
dotnet test tests/LP.Tests.Integration/LP.Tests.Integration.csproj -c Release --filter 'FullyQualifiedName~StockFoundationTests|FullyQualifiedName~OperationsTenantIsolationTests|FullyQualifiedName~FreshStarterPostgreSqlMigrationTests'
```

The unit suite writes the synthetic interoperability fixture needed by npm test. CI runs that focused unit class first, installs Microsoft Edge through Playwright and retains only screenshot evidence from this feature. Select the branch above and refresh allocation lists before choosing its till; choose the matching Available location before issuing stock. Local publishing is not deployment.

| Requirement | Delivered portion and limit |
| --- | --- |
| SRS-INV-04 | Atomic finite reservation and signed device delivery; completed-sale consumption remains future work |
| SRS-INV-05 | Prevents timeout/revocation release and unsafe reallocation; surrender/settlement is unavailable |
| SRS-NFR-03 | Confirmed 12-hour fixed-window policy and expiry tests; the proposed 10000-sale outage workload is not certified |
| SRS-SYN-09 | Live enrollment/key checks and ordinary clock-rollback detection; privileged snapshot/cloud-restore fencing remains future work |

## Remaining dependent work

Durable consumption ingestion, surrender/settlement, replacement-device recovery, offline staff/professional authorization, pricing/payment/fiscal policy, checkout and end-to-end sales reconciliation remain separate milestones. The approved 12-hour duration does not close their clinical, financial or operational decisions. Windows hardware, destructive storage loss, pilot load, real sign-in/MFA browser acceptance and deployed recovery remain acceptance gates.

## Subsequent implementation

[Milestone 5: unused stock budget returns](unused-stock-budget-returns.md) adds a limited surrender path for the never-consumable version-1 budgets described here. It supersedes this milestone's statement that all surrender is unavailable. Expiry/revocation holds remain unchanged, and consumption settlement, professional authority and recovery remain open. The evidence counts above describe the historical milestone 4 checkpoint.
