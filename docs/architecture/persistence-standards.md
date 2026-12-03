# Persistence Standards

> Last updated: 2026-06-01
>
> This document defines how LlanPharm uses EF Core, repositories, Unit of Work, soft delete, and feature-bound persistence code.

---

## 1. Decision

LlanPharm keeps the repository and Unit of Work pattern on top of EF Core.

EF Core already implements many repository-like and unit-of-work mechanics through `DbSet<T>` and `DbContext`, but the template still uses explicit repositories because they give us:

- A stable persistence boundary per bounded context.
- A consistent place for soft delete, specifications, paging, and query conventions.
- A domain/application-facing abstraction that avoids leaking EF Core everywhere.
- Cleaner feature slices: Application depends on feature contracts, Persistence provides implementations.
- A future seam if a feature needs read models, stored procedures, external stores, or specialized persistence.

The rule is not "create custom repository methods for everything." The rule is "use the generic repository by default, and add feature-specific repository behavior only when it earns its place."

Custom persistence context-related types use the project `DB` acronym. Use names such as `IamDBContext`, `IamDBContextFactory`, `DBContextHelper`, and `ITenantFilteredDBContext`. Keep Microsoft framework API names unchanged, for example `DbContext`, `DbSet<T>`, `AddDbContext`, and `IDesignTimeDbContextFactory`.

When creating `IDesignTimeDbContextFactory<T>` implementations for specific providers, always specify a provider-specific fallback connection string (e.g., `DesignTimeConfigurationFactory.GetConnectionString(..., fallbackConnectionName: "DefaultPostgreSqlConnection")`) so that the factory doesn't crash reading an incompatible global connection string (like `Encrypt=True` for Postgres).

---

## 2. Generic Repository Responsibilities

`IRepository<T>` and `Repository<T>` own common persistence operations:

- Create.
- Update.
- Hard delete where explicitly intended.
- Soft delete for entities implementing `ISoftDeletable`.
- Find by id.
- Find by condition.
- Count.
- Specification-based search.
- Batch update where needed.

If a feature operation can be handled cleanly by these methods plus a specification/query handler, do not duplicate it in the concrete repository.

---

## 3. Concrete Repository Responsibilities

Concrete repositories should be feature-bound and usually thin:

```csharp
internal sealed class IamMenuRepository(IamDBContext context)
    : Repository<MenuItem>(context), IMenuRepository
{
}
```

This is the preferred shape for normal aggregate repositories such as Menus, Permissions, Email Templates, and Failed Messages.

Concrete repositories may add methods only for persistence concerns that the generic repository cannot express cleanly.

Allowed reasons include:

- Aggregate-specific queries with required includes, ordering, or filters.
- Security/session/token lifecycle queries.
- Cross-table routing where the entity type is selected at runtime.
- Bulk operations that must be executed consistently within a bounded context.
- Persistence-specific cleanup or maintenance operations.
- Queries that would otherwise force EF Core details into Application handlers.

Not allowed:

- Repeating generic `Create`, `Update`, `Delete`, `FindById`, or `Search` methods per entity.
- Moving business orchestration into repositories.
- Calling repositories from controllers directly.
- Injecting `DbContext` into Application handlers.
- Creating a concrete repository just to rename generic operations.

---

## 4. Unit Of Work Boundary

The Unit of Work should coordinate `SaveChangesAsync`.

Repositories should normally stage changes only. They should not call `SaveChangesAsync` inside ordinary create, update, revoke, or delete methods unless the method is intentionally an atomic persistence operation and the exception is documented.

Preferred flow:

1. Application command handler calls repository methods.
2. Repository stages changes on the correct context.
3. Unit of Work commits once.
4. Transaction/pipeline behavior owns cross-operation consistency where applicable.

This keeps command handlers predictable and prevents partial commits inside a larger workflow.

---

## Transaction and delivery boundaries

Use the owning context's transaction for its business writes, audit facts, and any durable message they require. An external provider call belongs after commit or behind a persisted work item. Cross-context workflows record each completed step and recheck eligibility when resuming.

| Path | Commit and failure behavior |
| --- | --- |
| IAM account creation | The Identity store acquires the transaction-owned tenant admission lock. The account, role changes, profile and MassTransit notice commit in IAM together. The handler uses one captured instant for the account and event. A failed transactional attempt clears its tracked state before a retry. |
| Shared organization settings | The settings handler locks the tenant and setting key, checks the revision, and saves the override and append-only audit in one Shared transaction. Cache invalidation follows success. |
| ControlPlane first-administrator onboarding | Invitation intent and its delivery lease are persisted before email is sent. An expired lease can be retried, and reissuing replaces the previous link. During completion, ControlPlane can record the accepted invitation before IAM grants the role. IAM keeps access restricted until the account setup completes. A repeat request rechecks the current session, MFA, tenant, and invitation and resumes the remaining steps. |

`CompleteAsync` saves its own DbContext. `BaseUnitOfWork.ExecuteInTransactionAsync` dispatches pending in-process events before its final save and commit. The session-oriented retry wrapper has a different dispatch contract. Shared's `CompleteWithEventsAsync` has no production caller today. A call to any of these helpers provides atomicity only for writes enlisted in its transaction.

The [IAM publisher](../../src/Backend/Infrastructure/LP.Infrastructure/Contracts/Implementations/Common/MassTransitIntegrationEventPublisher.cs) stages account notices in the request's IAM DbContext. The [API registration](../../src/Backend/Api/LP.Api/Extensions/DependencyInjection.cs) starts both the IAM and Shared outbox delivery workers. Shared retains its existing tables and can drain earlier queued messages. IAM staging is explicit because MassTransit 8.5.12 uses one default scoped bus context when configuring the bus outbox. The current `IIntegrationEventPublisher` binding serves IAM account creation. A new bounded context must bind durable events to its own transaction and outbox instead of reusing this IAM-bound adapter. [Pinned MassTransit registration source](https://github.com/MassTransit/MassTransit/blob/v8.5.12/src/Persistence/MassTransit.EntityFrameworkCoreIntegration/Configuration/Configuration/EntityFrameworkBusOutboxConfigurator.cs)

Both workers use a shared notification that can wake more than one waiter. The default notifier in the pinned version stores one active wait and raised an error during the two-worker shutdown test. The notification wakes both workers and leaves each worker's cancellation independent. [Pinned MassTransit notification source](https://github.com/MassTransit/MassTransit/blob/v8.5.12/src/MassTransit/Middleware/Outbox/BusOutboxNotification.cs)

Each worker polls its configured physical database. A runtime with a dedicated stamp should point its host IAM connection at that stamp's database. Unbound hosts can route requests to connection overrides, which the default outbox workers do not enumerate. A database reached only through such an override still needs delivery from a runtime pointed at that database. Restart checks cover the configured database, including multiple tenant scopes within that database.

Outbox delivery is at least once. A retry sends the stored message ID. A consumer with side effects must make them idempotent using the message ID or a stable business key. Apply the additive SQL Server or PostgreSQL IAM migration before starting a release that uses the IAM outbox. Drain IAM messages before a rollback to an older binary, or retain the IAM outbox tables and resume delivery with a compatible worker.

## 5. Query And Search Pattern

For list screens and searchable APIs:

- Prefer request DTOs for search/filter/page inputs.
- Prefer specification objects or focused query handlers for reusable query rules.
- Keep UI services thin and API-backed.
- Keep filter names business-friendly, not database-shaped.
- Use `Any` for existence checks rather than `Count > 0`.
- Compose on `IQueryable` until tenant, security, status, search, ordering, paging, and projection have all been applied.
- Do not call `ToListAsync` before applying filters, role/user scope, paging, or projection unless the result is intentionally bounded and documented.
- Apply user-specific filters such as `UserId`, `TenantId`, role, status, and expiry in the database query, not after materialization.
- Use `CountAsync` only when the count is returned, logged, or used for a decision; never run count queries and discard the result.
- For cursor pagination, fetch `pageSize + 1` rows so the API can reliably determine whether a next page exists.
- Avoid N+1 query patterns. Do not run repository, `UserManager`, or lookup calls per row in a result loop; batch identifiers and map results in memory.
- Use `AsNoTracking` for read-only queries and tracked queries only when the entity will be mutated in the same unit of work.

The account administration list is the current UI/API reference flow for search, filters, pagination, table actions, dialogs, and confirmation flows.

---

## 6. Audit Actor Standard

Audit fields must capture a stable actor identifier, not a display name or free-text label.

- Use the authenticated user id for user-driven changes.
- Use an explicit system actor id only for bootstrap, background, or startup work where no human user exists.
- Do not write labels such as `DevelopmentSeed` into `CreatedBy`, `UpdatedBy`, `ActivatedBy`, `DeactivatedBy`, or `DeletedBy`.
- Creation fields are normally immutable after insert; development fixture seeders may normalize bad historical seed values.
- Access lifecycle methods must stamp both lifecycle fields and update fields. For example, grant access sets `ActivatedAt`, `ActivatedBy`, `UpdatedAt`, and `UpdatedBy`, and clears stale deactivation metadata.
- Revoke/deactivate flows must set `DeactivatedAt`, `DeactivatedBy`, `DeactivationReason`, `UpdatedAt`, and `UpdatedBy`.

---

## 7. Soft Delete Standard

Entities that represent business data or audit-relevant records should support soft delete unless there is a clear reason not to.

Soft-deleteable entities should:

- Implement `ISoftDeletable`.
- Have EF query filters excluding deleted records by default.
- Use repository `SoftDeleteAsync` or aggregate methods such as `MarkAsDeleted`.
- Preserve hard delete only for explicit purge/retention scenarios.

Delete actions exposed to users should normally be soft deletes.

---

## 8. Accepted Exceptions

Some repositories are expected to be less thin because their persistence behavior is not generic.

Current accepted examples:

- `SharedLookupRepository`: routes a runtime `LookupType` to separate lookup tables and creates the correct concrete lookup entity.
- IAM token/session/TOTP repositories: contain security lifecycle queries such as active tokens, active sessions, expired secrets, revocation, and cleanup.
- Profile upsert repository methods: centralize persistence-specific "create or update by user id" behavior.

Even for accepted exceptions, the repository should still avoid unnecessary `SaveChangesAsync` calls and avoid business orchestration.

---

## 9. Review Checklist

When adding or reviewing a repository, check:

- Does the feature already get what it needs from `IRepository<T>`?
- Is this concrete repository method truly persistence-specific?
- Could this be a specification/query handler instead?
- Does it avoid duplicating generic CRUD?
- Does it avoid business orchestration?
- Does it respect soft delete and query filters?
- Does it avoid committing changes before the Unit of Work?
- Does it avoid materializing before filtering, paging, or projection?
- Does it avoid N+1 calls inside result loops?
- Does every cursor-paged query fetch `pageSize + 1` before trimming the response?
- Is the repository placed under the correct feature folder?

If the answer is unclear, start with the generic repository and add a concrete method only when the use case proves it needs one.

### PostgreSQL JSONB
When using PostgreSQL as the primary database provider, you can safely utilize jsonb columns for unstructured or highly dynamic data (e.g., audit trails, untyped webhook payloads, or form submissions) when appropriate. PostgreSQL handles jsonb extremely efficiently and allows GIN indexing on these columns, providing excellent performance for complex queries. Ensure that business-critical relational data remains strongly typed.

## Fresh starter baseline and concurrency

Only IAM, Shared and ControlPlane ship in the starter. Generate one migration per provider present in the repository in Features/{Context}/Migrations/{Provider}; each context has its own migration history. A fork keeps one provider (see [database provider selection](database-provider-selection.md)); provider-specific code in shared files sits inside `<db:Provider>` markers. InitialStarter targets an empty database. Existing downstream database upgrades require a separate migration strategy.

SQL Server uses native rowversion. PostgreSQL stores a required byte concurrency token and assigns a new cryptographically random value on every added/modified row through DBContextHelper. EF includes the original value in update predicates; conflicting writers fail rather than overwrite silently. ControlPlane applies this convention even though its registry is deliberately not tenant-filtered.

PasskeyChallenge is an explicit exception to soft delete. It is transient, tenant-scoped ceremony state with five-minute expiry. Atomic conditional deletion gives one consumer ownership; failed and malformed attempts consume the challenge. Do not replace this with a distributed-cache read/remove pair.

Shared's initial baseline also installs the provider-specific Quartz schema without the historical reset/drop statements. EF's context history protects repeat execution. Quartz reads DefaultConnection, which must point to the database containing those tables.

## Operations registration retention

PharmacyBranch and TillRegistration retain stable ownership and installation identifiers through deactivation/revocation. EnrollmentAudit is append-only through application endpoints. These three named entities are narrow soft-delete exceptions: no delete API is exposed, and future retirement/recovery must preserve revocation and outstanding-authority evidence. Other Operations entities retain the default soft-delete standard. The architecture suite names these exceptions and forbids delete endpoints on the enrollment controller.

This describes the current lifecycle behavior, not an approved indefinite retention policy. Privacy retention and any future purge workflow remain in the decision register.


## Pharmacy stock retention and reconciliation

Operations stock posting atomically writes an inventory event, movement snapshots, balance projection and reviewed source document/transfer. Catalog identities support soft delete; StockBalance, StockDocument/Line, StockTransfer/Line, InventoryEvent and StockMovement are narrow retained-fact/projection exceptions in the architecture tests. No stock delete API exists. These exceptions preserve custody and source history, not an approved legal retention duration.

The aggregate ledger reader explicitly retains tenant predicates when ignoring catalog soft-delete filters for historical reconciliation. Quantity mutation compares the relevant movement sums with projections before writing. Per-tenant transaction-owned locking coordinates low-volume stock administration with enrollment/branch closure; do not reuse this as a high-throughput checkout design without review. See [milestone scope and evidence](../development/catalog-stock-foundation.md).

Stock source references are trimmed and normalized to uppercase before uniqueness checks/storage; canonical request payloads retain original input. A receipt event also carries a normalized reference, unique per tenant, event kind and source transfer, with a relational nonempty-reference check for receipt events. This backs up operation-ID replay when browser operation state is lost, without accepting the same physical receipt as new quantity.


## Retained stock authority and unused returns

StockAuthorityWindow, StockAllocation and StockBudgetReturn are retained Operations facts without delete endpoints. The additive unused-return migration links the window to the receipt using a same-tenant, same-window composite foreign key and requires closure when that marker exists. Only this retained marker removes an allocation from reservation aggregates; expiry, revocation and a generic closed timestamp cannot release it. Receipt insertion and window closure share the Operations Unit of Work transaction and tenant lock, without a physical stock movement. Historical verification keys are required to validate original budgets and deliver receipts. A destructive Down migration or rollback to readers that ignore returned markers requires reconciliation and is not a safe business reversal. These are technical retention exceptions, not a legal retention period. See [unused budget return evidence](../development/unused-stock-budget-returns.md).


## Offline inventory journal

Operations retains OfflineStaffAssignment, OfflineStaffAuthority, StockConsumptionEntry and StockWindowSettlement as explicit no-delete exceptions. Entry identity, window sequence and trimmed use reference are unique; tenant/window foreign keys prevent cross-window authority or settlement pointers. Existing allocations default to budget-only purpose and zero consumed quantity, so an upgrade cannot promote them into consumable rights. Reservation aggregates use original quantity minus accepted consumption and exclude only durable return/settlement markers. The ingestion transaction validates an entire bounded batch before changing tracked entities. Consumption entries retain the signed human ActorId separately from system ingestion audit; movement history resolves those actors through a bounded batch lookup. See [protocol and evidence](../development/offline-staff-and-consumption.md).

## Professional access evidence

Operations retains professional identity/credential, branch duty/premises, policy and access-audit records without delete endpoints. Independent retirement preserves a corrected registration identity's history and excludes it from new eligibility; replacements receive new identities. Credential/premises renewals append revisions; policy changes append versions. Current selection includes revocation/expiry before testing eligibility, so stale older evidence does not revive. Tenant/composite branch foreign keys bind approval evidence. The shared convention stores enum categories as strings; policy action masks use explicitly validated integer properties and relational bounds, preserving the existing convention. These lifecycle exceptions do not establish a legal retention period. See [M7 boundaries and review inputs](../development/professional-branch-authority.md).

Clinical intake retains patient identities, merge facts and draft prescription metadata. The Operations transaction serializes merges with intake creation. The records preserve original patient links and enforce tenant-scoped patient and branch references. The no-delete architecture exceptions apply to these three entities. The live pilot still requires a reviewed correction and retention workflow.

PrescriptionEvidence is a retained Operations record. The attachment bytes are encrypted for the tenant and evidence ID and commit in the same transaction as upload metadata. A tenant/intake foreign key keeps the record attached to its owning draft. Read queries project status without the cipher payload. Preserve the no-delete exception until evidence disposition and key recovery have been reviewed for the pilot.

PrescriptionSafetyRevision retains an encrypted, tenant-bound intake snapshot. The Operations transaction enforces expected revision and operation replay, and the tenant/intake foreign key preserves scoped history. Earlier snapshots retain the original observed evidence and selected diagnosis release. Preserve the no-delete exception until approved lifecycle and key recovery decisions are recorded.

PrescriptionRegimenRevision retains a protected draft and a separately protected, single independent review. A tenant/intake foreign key and unique line revision preserve lineage. The tenant transaction holds while the application checks current professional authority, product evidence and expected revision. A correction appends a draft and preserves the old review in history. See [regimen persistence and migration evidence](../development/prescription-regimens.md#data-and-verification).

PrescriptionSupplyRule retains versioned product classification under an exact tenant and branch policy. PrescriptionReleaseDecision retains encrypted decision evidence, the signed-in actor, a stable line sequence and the quantity authorized. Composite keys bind the decision to the exact regimen revision. The Operations tenant transaction protects both the expected sequence and the remaining authorization balance. Corrections and holds preserve the earlier authorization ledger. [Release persistence and scope](../development/prescription-release.md#persistence).

ProductPack keeps immutable name and conversion per version. The root retains the tenant's barcode. ProductPackChange retains the proposal and one review by an independent actor. Pack publication and stock document posting share the Operations tenant transaction. A current pack ID or a pre-upgrade document's canonical input fences posting against a change in conversion. Posted inventory movements keep the original quantity and product snapshot. [Pack lifecycle persistence](../development/reviewed-pack-lifecycle.md#persistence-and-concurrency).

Stocktake, StocktakeLine, and TransferDiscrepancy keep count and custody evidence in Operations. The tenant transaction captures an observation checkpoint and admits changes to count and transit projections. Reviewed variance posts the movement and projection together. Transfer loss closes the identified transit quantity alone. [Inventory review and custody](../development/stocktake-transfer-and-reorder.md#persistence-and-verification).

CatalogProduct retains the stable SKU and stock identity with a current reviewed version. CatalogProductChange retains the proposed and previous terms, independent review and published version. Publication and retirement share the stock transaction and check unresolved reserved quantity before changing stock policy. Dated and explicitly undated lots keep their actual expiry state. The current application verifies v2 grant terms without reserializing historical signed envelopes. [Product lifecycle and verification](../development/catalog-product-lifecycle.md#persistence-and-acceptance).
