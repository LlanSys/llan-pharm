# Unused stock budget returns

30 November 2026. Implementation milestone 5, following [signed stock allocations](signed-stock-allocations.md). Delivery is tracked in [Delivery and Decisions](../planning/09-Delivery-and-Decisions.md); this is a bounded part of Stages 2/3 and SRS-INV-05.

## Scope and decisions

A registered till can freeze a complete working window and request return of its unused version-1 stock budgets. A connected manager with MFA and `stock.allocate` completes the return using fresh proof from that installation. The Operations transaction retains a signed receipt, closes the window and releases its reservations without changing physical quantities, movements or valuation.

This path accepts only intact signed `stock-budget-only` / `pilot-12h-v1` budgets. They have never authorized checkout. It cannot reconcile consumed grants, completed sales, a lost or revoked device, or future consumable policy versions. Staff/professional authorization, consumption ingestion and full settlement remain separate milestones. The owner-confirmed maximum remains 12 hours per working shift; returning a budget never extends its window. Expiry or revocation alone releases nothing.

The existing modular monolith and Operations Unit of Work own the transaction. A transaction-owned tenant advisory lock serializes issuance, return and competing stock operations. The new retained `StockBudgetReturn` fact is linked to the same tenant and window by composite foreign keys. Reservation readers exclude only windows with that durable return marker. A closed or expired timestamp by itself cannot remove a hold.

Receipts count allocations and bind their immutable IDs. Quantities across unlike base units are never added together; the existing batch/location positions remain quantity evidence. A technical cap of 5000 allocations per window matches the bounded 100 pages of 50 records in the PWA. This is a protocol capacity limit, not a measured pilot scale promise.

## Operator workflow

1. Publish and serve the till through the API as described in the allocation milestone. Configure a dedicated signing key and retain historical verification keys. Register a till, open its fixed window and issue stock budgets through the connected Catalog and Stock allocation tab.
2. On the till, refresh allocations and explicitly download remaining pages. Use **Freeze Unused Budgets** only when the local prototype grant, sale and outbox journals are empty. The till stores a permanent freeze before requesting or signing a handoff.
3. Copy **Return handoff for your manager** into the connected allocation tab. Add the review reason and choose **Complete Unused Return**. This requires the existing chain MFA policy and `stock.allocate`; `stock.view` alone cannot complete it.
4. The proof expires after two minutes. If it expires, use the till's renewal action while the source stays frozen. Keep the same audit reason when retrying an already committed return. Changed business content cannot reuse its identity.
5. Refresh the till to obtain its retained signed receipt. A lost manager response leaves the till **Frozen - Return Pending** until read-only delivery confirms **Returned - Reservation Released**. The old window remains frozen after browser restart and offline reload.

If new allocations were issued after preparation, the server refuses the incomplete manifest. Refresh all pages of that window and renew the handoff while it remains frozen. The fresh manifest receives a new return identity. Preparation uses cached verified pages and one scoped challenge so public rate limiting does not force a large window to restart its download repeatedly. A rate-limit or network error retains local evidence; retry after the limit resets. Stop and investigate local activity, stock/ledger discrepancies or revoked installation errors; this workflow cannot resolve them.

The original prototype storage APIs for grants and sales are permanently fenced after any freeze. They are proof primitives and are not production checkout. Future consumption requires a separately reviewed purpose and journal protocol. Browser storage is not tamper-proof: privileged profile rollback or destructive local loss still requires the planned recovery protocol.

## Wire and persistence contract

The manifest is uppercase SHA-256 hex over sorted lowercase D-format allocation GUIDs joined by a single newline, without a trailing newline. Duplicate, empty and over-capacity sets are refused. A P-256 SHA-256/P1363 device signature binds this exact UTF-8 frame:

```text
llanpharm-unused-budget-return-v1
{tenantId}
{deviceId}
{installationId}
{windowId}
{returnId}
{manifestHash}
{allocationCount}
{challenge}
```

The protected challenge also binds the tenant, device, installation, selected window, page zero and short expiry. A read-domain signature cannot authorize a return. The API derives the tenant from its resolved context; the request does not select write tenancy.

`POST /api/v1/operations/stock/authority/unused-returns` accepts the proof and review reason. `GET` on that path provides a fresh 50-record page of retained returns to `stock.view`. Both use existing chain MFA and module enforcement. Only the authenticated completion action permits a 12288-byte request to accommodate proof plus a 1000-character Unicode reason; the existing proof-delivery actions retain their 4096-byte limit. No anonymous mutation route was added.

The existing two public read-only challenge/download routes accept an optional protected `windowId` filter. Download includes `Returned` state and a retained signed receipt with purpose `unused-stock-budget-return`, policy `budget-only-return-v1`, scope, manifest, count and completion time. The browser verifies it before saving a separate permanent return marker; the marker dominates older issued pages. The nonce/request hash binds delivery to the requested challenge.

Before any new return commits, the server checks live installation and branch ownership, exact complete allocation set, each original server signature and never-consumable policy, signed/persisted scope and quantities, and current stock/ledger/held consistency using one database query. The receipt insert and same-window closure commit atomically. Identical committed replay returns the original result even after its challenge expires; it cannot release again. A changed reason or manifest under the same identity fails.

The additive Operations PostgreSQL migration is `20261130011853_UnusedStockBudgetReturns`. Existing windows start with a null return marker and retain all holds. IAM and ControlPlane require no new migration or permission. No application database was updated. Review migration scripts and back up before an approved deployment. Do not run the destructive Down migration after returns exist: it removes retained evidence and cannot safely undo their business effects. Rolling back to an older reservation reader also requires reconciliation because that reader does not understand returned holds.

## Verification

Full Release build and local PWA publish passed. All 323 unit tests, 72 architecture tests and 25 Edge storage/protocol cases passed with no skips. All 40 scoped PostgreSQL/API/migration/published-browser cases also passed with no skips. The suite covers concurrent issuance/return, competing returns, tenant and permission denial, incomplete manifests, expired proofs, preserved holds, ledger mismatch, future consumable-purpose denial and same-window foreign keys. The published PWA recovers a lost acknowledgement across actual offline browser restarts. All seven manager panels were checked at 1440 and 390 pixels, with no page overflow or clipped table values; the return screens were visually reviewed. Focused formatting, 19 formatter preservation fixtures and package-policy checks passed. The build retains existing analyzer warnings, and the local PWA publish reports that the optional wasm-tools optimization workload is not installed.

Evidence is retained locally under ignored `tmp/verification/budget-returns` and `tmp/budget-return-*.log`. Unit tests generate ephemeral synthetic interoperability fixtures; do not commit or upload their device private keys. CI retains screenshots only and generates fixtures before browser tests. No patient or customer data is required.

Reproduce with .NET 10, Docker and the pinned Playwright dependencies available:

```powershell
dotnet build LlanPharm.slnx -c Release --no-restore -p:UseSharedCompilation=false
dotnet test tests/LP.Tests.Unit/LP.Tests.Unit.csproj -c Release --no-build
dotnet test tests/LP.Tests.Architecture/LP.Tests.Architecture.csproj -c Release --no-build
dotnet publish src/Frontend/Web/LP.UI.Till/LP.UI.Till.csproj -c Release -o artifacts/till
npm ci --ignore-scripts --prefix tests/LP.Tests.Browser
# Install pinned Chromium or set LLANPHARM_BROWSER_CHANNEL=msedge.
npm test --prefix tests/LP.Tests.Browser
dotnet test tests/LP.Tests.Integration/LP.Tests.Integration.csproj -c Release --filter 'FullyQualifiedName~StockFoundationTests|FullyQualifiedName~OperationsTenantIsolationTests|FullyQualifiedName~FreshStarterPostgreSqlMigrationTests'
```

The unit suite must run before module tests to generate both .NET-signed fixtures. Published-browser tests use a real disposable API/database and a separate synthetic authenticated manager; their loopback-only manager bridge deliberately loses the response after commit. They do not prove human sign-in/MFA browser acceptance. Application deployment, hardware certification, full consumption settlement, offline staff authorization, disaster recovery and pharmacist/finance/pilot acceptance remain open.
