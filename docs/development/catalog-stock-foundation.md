# Legal ownership, catalog and stock foundations

Date: 29–30 November 2026. Implementation milestone 3.

## Scope and design decisions

This milestone extends the existing Operations bounded context and its PostgreSQL Unit of Work. It provides connected, MFA-protected chain administration at **Catalog & Stock**, `/operations/stock`. The till PWA receives no stock authority from this work.

The existing tenant remains the pharmacy chain. A chain can contain several legal owners; each branch is bound to one legal owner and one business time zone before a stock location can be created. Existing branches start unbound. Once bound, ownership and time zone cannot be changed through this slice. Cross-owner stock documents and transfers are refused; intercompany procurement/accounting needs its own workflow.

Catalog, batch identities and stock custody share Operations for atomic posting under one transaction. IAM retains account and permission ownership, and no application layer references EF Core. A future split into separately deployed services would require a new transaction and integration contract; this milestone does not introduce that operational cost.

### Catalog stewardship

Ingredients, formulations, commercial products and packs have separate identities. A formulation records each ingredient's strength numerator, denominator and units, together with dosage form, route and release. Combination ingredients and modified release therefore remain explicit. Product categories cover Medicine, Device, Consumable and Retail; medicine products require a verified formulation and registration reference. Source, source version and permitted use are required provenance fields. A different actor verifies a formulation and approves a product using an evidence reference. Pack creation requires catalog approval permission and an approved product.

M3 covers catalog creation and review. [M9.1 reviewed pack conversions and retirement](reviewed-pack-lifecycle.md) adds successor versions and withdrawal for packs. The wider commercial product lifecycle stays in M9.

Pack conversion is an immutable positive integer number of the product's base unit. Arithmetic is checked; no floating-point conversion, rounding or inferred dimensional conversion is used. Optional normalized barcodes resolve a particular pack. Whole-container-only is captured as product metadata for future dispensing rules; it is not clinical authorization. Units, expiry, release and strength must be supplied from the actual source. The application does not seed medicinal facts, claim therapeutic equivalence, license a terminology dataset or verify regulatory validity automatically.

### Ledger and custody

A batch belongs to a legal owner and commercial product, with immutable lot and expiry. This slice requires a verified expiry for every batch; non-expiring stock needs an explicit policy/model extension rather than a fabricated date. Locations belong to an owned branch and distinguish Available from Quarantine. A batch restriction blocks availability without deleting physical quantities. Conservative storage eligibility requires an active branch, active approved catalog and location, available storage, positive quantity, no restriction, and expiry strictly after the branch's current business date. Eligibility is a stock preview, not permission to sell or dispense.

Opening, Receipt and Adjustment documents begin as drafts. Receipt quantities add stock; opening/count adjustment quantities are physical targets, converted from the explicitly selected pack where applicable. Counts capture the expected position and cannot post after intervening stock movement changes that position. Zero-change count lines are refused. A different authorized actor posts using review evidence. Posting atomically records an inventory event, immutable movement snapshots, the balance projection and the reviewed document. Positive quantities into Available must meet current storage eligibility. Restricted/expired physical receipts can instead be recorded in Quarantine.

Source references are trimmed and normalized to uppercase, and are unique per legal owner and document kind while active. Original submitted values remain in the canonical source payload. Unposted documents and unissued transfers can be rejected/cancelled with a reason. A corrected draft may reuse a rejected reference under a new operation ID; rejected records remain visible. Posted documents and issued transfers cannot be erased or cancelled. Corrections require new reviewed work. These controls protect quantities; a full blind stocktake, cutoff reconciliation and financial correction workflow remain future work.

Transfers require request, different-actor approval, issue and one or more actual receipts. Issue reduces source stock once. The outstanding requested quantity remains in transit, visible on the transfer lines; partial receipts credit only the quantity received. Concurrent issues cannot overdraw a location and concurrent receipts cannot exceed the outstanding quantity. Restrictions that change in transit require receipt into a specifically selected Quarantine location in the destination branch. There is no silent loss/write-off closure or cross-owner transfer.

Operations mutations use the existing transaction-owned per-tenant PostgreSQL advisory lock. This deliberately serializes low-volume administration and avoids inconsistent lock ordering between enrollment, stock posting and branch closure. It is not a proposed high-throughput checkout lock. Balance changes are checked against summed ledger movements before posting; a mismatch is exposed by reconciliation and blocks affected writes. Branch deactivation refuses remaining physical stock, pending documents and unfinished transfer custody.

Client-generated operation IDs provide exact request replay for stock draft creation, imports, restrictions and transfer receipts. Reusing an ID for different work fails. Posting and issue retries return their committed source result without another movement. A normalized receipt reference is unique per transfer in the application and database, so losing the browser operation ID cannot silently record the same partial receipt twice. Use a distinct source reference for each actual receipt; a repeated reference requires reviewing current custody. Catalog/identity creation disables automatic transport retries; refresh the lists after an uncertain result before creating another record. All authority comes from the resolved tenant and current actor, never a tenant ID in the request body.

Source base-unit costs are captured in KES with up to six decimal places. They are evidence, not a valuation calculation or a journal entry. Moving-average policy, period locks, supplier accounting and financial opening balances remain under DEC 06 and DEC 14.

### Imports and management UI

The connected Blazor page uses typed HTTP contracts, explicit permissions, current MFA proof and fresh paged queries. Ownership, catalog, batches, documents, transfers and reconciliation have separate tabs. Document/transfer details expose immutable line quantities and review status before action. Reference data, product searches, batches and journals are fetched in bounded pages of 50 with a next-page indicator. Reference selectors use the selected reference page; barcode lookup can find a pack outside that page. This is chain-wide administration; branch staff scope remains separate.

Opening CSV accepts UTF-8 up to 64 KiB and 100 rows, with quoted fields and invariant values:

```csv
Sku,Lot,ExpiryDate,BaseQuantity,BaseUnitCost
SYNTHETIC-SKU,TEST-LOT,2030-12-31,100,2.500000
```

Use real approved SKU/lot evidence, not the synthetic example. Dates use `yyyy-MM-dd`; quantities are integer base units. Preview validates every row, duplicate SKU/lot, approved products and existing lot expiry before saving any batch or draft. Missing batch identities can be created only after all rows pass. Preview changes no quantity. A second actor reviews and posts the resulting opening document; its position must still be zero. This is a bounded opening-stock import, not a general master-data migration tool.

## Access and execution

New permissions are `catalog.view`, `catalog.manage`, `catalog.approve`, `stock.view`, `stock.manage`, `stock.approve` and `stock.transfer`. API endpoints require the existing ChainAdministration MFA policy plus their own permission. Core owns the initial setup page. Chain Administrator role template version 2 groups these grants with branch/till administration; existing staff are not automatically promoted. Use normal role-template administration and a second authorized reviewer account.

Three additive migrations are included: `CatalogAndStockFoundation` (Operations), `CatalogAndStockPermissions` (IAM) and `CatalogAndStockCatalogue` (ControlPlane). The Operations migration adds nullable branch ownership, time zone and 15 explicitly configured stock/catalog tables, with composite tenant foreign keys, check constraints, restricted deletes and concurrency tokens. Its upgrade does not delete existing records. The seed migrations add the page/permissions and update the role-template permission list.

Apply to the intended configured application database using its own secrets:

```powershell
dotnet ef database update -c IamPostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
dotnet ef database update -c ControlPlanePostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
dotnet ef database update -c OperationsPostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
```

Operations is already part of setup, isolated provisioning, migration bundles and destination schema verification from the enrollment milestone. No deployment script or connection string needs copying. Downgrading would remove the new tables and lose their facts; use the normal backup/restore and reviewed migration process rather than treating Down as business rollback.

To use the page: create legal owners, bind existing branches, create locations, enter and independently approve catalog definitions/packs, then create batches. Prepare/import opening stock and have a second actor inspect and post it. Reconcile balances against movement totals before issuing approved transfers. Receipt stock that is physically held but unavailable into Quarantine. An unbound branch cannot start stock operations.

## Verification

Implementation and local verification are complete. Evidence is under ignored `tmp/verification/stock` and `tmp/stock-*.log`.

| Check | Result |
| --- | --- |
| Full solution Release build | Passed, zero errors; 666 existing/generated analyzer warnings were emitted |
| Unit suite | 308 passed, zero skipped |
| Architecture suite | 69 passed, zero skipped, including all four context snapshots |
| Expanded stock PostgreSQL/API/component suite | 11 passed, zero skipped, including the receipt-reference concurrency and state-loss guard |
| Existing enrollment/readiness regressions | Eight passed earlier in this milestone |
| Package policy | Passed: 14 projects, 86 central versions |
| Focused source formatting | Passed, including the native workflow and final 154-file logical-layout check |
| Visual review | Actual component and six desktop content panels inspected at 1440 pixels; 390-pixel view retains column labels; no page-wide overflow |

PostgreSQL/API tests use disposable Testcontainers and synthetic tenants. The fixture applies the actual Operations migration twice. Cases cover tenant/MFA/permission and ownership fences, catalog stewardship, exact packs, immutable snapshots, concurrent posting/issue/receipt, stale counts, partial custody, quarantine, imports, retirement history and reconciliation mismatch. The added source-reference case races distinct operation IDs against the same normalized receipt reference and checks document/transfer duplicates after client state loss. Component rendering uses the actual Blazor page, standard MudBlazor providers, real API fixture data and a test authenticated session; it is not human password/MFA browser acceptance.

An initial component-harness dependency omission and a partial-file naming failure were corrected. The guarded temporary layout pass refused a page change it could not prove equivalent and left that page unchanged. Subsequent full builds and the applicable suites passed. The temporary layout project definition was archived under ignored verification output; it is not a shipped solution project.

Run the backend checks with Docker available:

```powershell
dotnet build LlanPharm.slnx -c Release --no-restore -p:UseSharedCompilation=false
dotnet test tests/LP.Tests.Unit/LP.Tests.Unit.csproj -c Release --no-build
dotnet test tests/LP.Tests.Architecture/LP.Tests.Architecture.csproj -c Release --no-build
dotnet test tests/LP.Tests.Integration/LP.Tests.Integration.csproj -c Release --no-build --filter 'FullyQualifiedName~StockFoundationTests'
```

The component check also exercises quoted CSV and invalid-date parsing, and saves its rendered HTML for local visual inspection. The Windows PWA storage/enrollment browser suites were not changed by this milestone; their earlier evidence remains in their own records.

## Requirements and remaining work

| Requirement | Delivered boundary |
| --- | --- |
| SRS-TEN-03 | Legal owners, immutable initial branch ownership and cross-owner stock fences |
| SRS-CAT-01/02/03/05/06 | Structured local catalog, provenance/review and exact pack/barcode foundations; licensed master datasets and clinical equivalence remain separate |
| SRS-INV-01/02 | Immutable quantity ledger, balance reconciliation, batch/expiry/restriction and quarantine foundations |
| SRS-INV-06 | Same-owner issue, in-transit custody and partial receipt with retry/concurrency controls |
| SRS-INV-07 | Reviewed count adjustments and stale-position detection, not full stocktake orchestration |
| SRS-PUR-07 | Bounded reviewed physical opening-stock import, not financial opening balances |

This is a defined Stage 3 foundation slice, not completion of Stage 3 procurement. Supplier masters, purchase orders, supplier credit notes, recall dissemination, full stocktake orchestration, inventory valuation, general ledger/fiscal integration, pricing and prescription decisions remain unimplemented. Signed bounded stock grants, offline staff/clinical authority, checkout and synchronization remain prerequisites for real offline sales. Recovery and retention policy decisions remain open.

Catalog identities support soft delete in persistence; no delete API is provided here. Stock balances, document/transfer headers and lines, inventory events and movements are narrow retained-fact/projection exceptions to generic soft-delete requirements. Corrections retain source attribution and snapshots. This implementation choice is not an approved legal retention duration; a future retention/recovery design must preserve custody and audit consistency.

No real developer or production database was updated, no remote CI or deployment was run, no patient data was used and no human management acceptance is claimed by this implementation milestone. The next dependent product milestone is signed, bounded stock and staff authority before checkout; remaining procurement can proceed as its own reviewed scope.
