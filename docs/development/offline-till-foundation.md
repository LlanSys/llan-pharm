# Offline Till Foundation

Date: 29 November 2026

> Historical first-slice record. Initial online enrollment is now implemented by [milestone 2](branch-till-enrollment.md); the limits below describe the original storage proof.

## Scope

This is the first LlanPharm implementation slice after cloning. It imports the requirements pack, verifies the renamed baseline and introduces a separate Blazor WebAssembly PWA client. The existing Interactive Server application remains the connected management portal.

The visible till page performs actual local storage readiness checks and can request browser persistence. It does not enroll a device, grant access, dispense medicine, collect payments or synchronize with the cloud. Local transaction primitives are exercised with synthetic data through browser tests.

## Local persistence boundary

The till uses a versioned IndexedDB database with metadata, stock grants, committed cash-sale records and an outbox. Every write uses an IndexedDB transaction with strict durability requested. Scope binds the dataset to tenant, branch, device and installation epoch.

A local cash-sale commit normalizes exact integer quantities and KES minor-unit money, aggregates repeated grant lines, checks the assigned balance, increments the installation sequence and writes the sale and pending outbox record atomically. Identical retries return the original result. A reused operation ID with changed content is rejected. Reimporting a consumed grant cannot replenish its remaining quantity.

These are storage invariants. The bind and grant methods do not authenticate enrollment or verify server signatures. There is no authorized sales UI or upload endpoint. Trusted enrollment, signed stock and prescription authority, professional review, pricing policy, expiry and recall rules must exist before these primitives can be used for real pharmacy work.

The initial journal intentionally supports integer base units and cash in KES. It does not implement fractional clinical units, split tenders, tax calculation, accounting, fiscal issuance, credit or refunds. The shared request and production domain contracts remain future work.

## PWA behavior

The published service worker caches versioned application assets and the navigation shell. It does not cache API responses, authorization-bearing requests, patient records or arbitrary fetched resources. It does not force a waiting worker to activate or reload a client during work.

Development builds do not enable offline caching. Browser tests exercise the published Release output. Correctness does not depend on background synchronization. The first supported deployment serves the client at its own origin root; subpath hosting needs separate configuration and acceptance.

## Run and verify

Build the client:

```powershell
dotnet publish src/Frontend/Web/LP.UI.Till/LP.UI.Till.csproj -c Release -o artifacts/till
```

Install the pinned browser test dependency and browser, then run the tests:

```powershell
npm ci --prefix tests/LP.Tests.Browser --ignore-scripts
Push-Location tests/LP.Tests.Browser
npx playwright install chromium
npm test
Pop-Location
```

The test runner serves the published static files on a temporary loopback port and closes the browser and server afterward. LLANPHARM_TILL_ROOT can select another published wwwroot. LLANPHARM_BROWSER_CHANNEL can select an installed Edge or Chrome. LLANPHARM_NODE_MODULES can point to a preinstalled node_modules directory for the same pinned Playwright version.

For development, run the Till profile from Visual Studio or dotnet run with the till project. Its HTTP listener uses a dynamic loopback port; open the address printed by the host. No new fixed workstation port or provider credentials are introduced.

## Verification record

- Renamed baseline: full Release build passed with 521 inherited warnings and zero errors.
- Baseline unit tests: 302 passed with no skips.
- Baseline architecture tests: 64 passed with no skips.
- Final solution: strict CI restore and full Release build passed across fourteen projects, with 521 warnings and zero errors.
- Package policy: fourteen projects and 86 central versions passed; policy fixtures passed two accepted cases and 27 rejection cases.
- Final unit tests: 302 passed with no skips.
- Final architecture tests: 65 passed with no skips, including the independent till-client dependency boundary.
- Published till: Release publish passed. All fourteen browser tests passed in headless Microsoft Edge on Windows, with no skips.
- Visual review: the published device-readiness screen was inspected at 1280 pixels wide. Online and offline screenshots were captured under tmp/verification/till.
- CI workflow: added for published-client verification with pinned Playwright and Microsoft Edge (`LLANPHARM_BROWSER_CHANNEL=msedge`); remote execution has not occurred because no downstream remote is configured.

Browser coverage includes local scope rejection, atomic stock and journal commit, exact cash change, page reopening, actual browser process restart, repeated operation delivery, changed payload detection, concurrent tabs, immutable grant import, invalid inputs, repeated grant lines, aborted writes, an injected quota failure during a real IndexedDB transaction and offline published reload. These cases were executed successfully against real browser IndexedDB. The quota case injects a QuotaExceededError at the outbox write; it does not establish behavior under physical disk pressure.

## Limits and next slice

Actual browser quota pressure and physical disk exhaustion remain separate certification work; the quota fault test injects the native exception at the outbox write and verifies rollback and recovery. Strict durability does not protect against disk failure, user deletion of site data, a compromised browser or privileged local rollback. A local binding is not proof of identity. Cloud grants cannot be returned merely because a disconnected device times out. Browser persistence permission does not constitute a backup.

Cloud database migrations, development-account bootstrap, real tenant sign-in, provider acceptance, printer certification and deployments have not been performed in this slice. No downstream Git remote is configured.

The next product slice is chain, branch and registered-device ownership with protected enrollment APIs. It must connect the offline client to existing IAM authority before introducing catalog and stock authority workflows. Clinical, finance, privacy and commercial policies in the decision register remain subject to their named review owners.
