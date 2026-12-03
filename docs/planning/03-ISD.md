# LlanPharm Initial System Design

Version 0.1 | 29 November 2026 | Status Proposed design | Document ISD

## Purpose and design status

This ISD defines an implementable starting architecture for the confirmed chain and independent offline till requirements. ISD means Initial System Design in this pack. It is separate from the Interface and Integration Specification. Component boundaries and algorithms are proposals; client durability stock authority and integration decisions must pass the evidence gates in the delivery plan.

## Architecture decision

Retain a modular monolith in the cloud with Clean Architecture dependencies and vertical slices inside bounded contexts. Use the StarterTemplate IAM Shared and ControlPlane capabilities without inserting pharmacy entities into IAM. Add a client executing locally for till workflows. The existing Interactive Server portal remains connected; it cannot execute independently merely by adding a service worker.

Use Blazor WebAssembly PWA as the proposed till platform. Initial certification covers Windows and a selected Edge and Chrome support matrix. Browser storage and printer behavior require proof before this becomes a release commitment. A native wrapper is a contingency rather than current scope. These choices retain the user's web first direction and .NET expertise [SRC 04 SRC 05].

## Logical topology

![Logical cloud and independent till topology](assets/logical-architecture.png)

Cloud contains API hosts a connected management portal background workers a central relational database private object storage cache messaging and provider adapters. The central application can run in a pooled tenant stamp or an isolated stamp as supported by StarterTemplate. Windows clients load the PWA then execute against local transactional storage and exchange scoped operations with cloud synchronization endpoints.

A branch local server is not required for independent till operation. Optional LAN coordination must not become an undisclosed dependency. The cloud remains the central issuer of scarce authority and the consolidated record. A till is authoritative for its unsynchronized completed local journal within the authority already assigned to it.

## Bounded context ownership

| Context | Owns | Published operations |
| --- | --- | --- |
| Catalog | Ingredients formulations products packs classification and reference versions | Resolve item and obtain versioned catalog projection |
| Supply and Inventory | Orders receipts batches custody balances reservations allowance grants and movements | Reserve or grant authority post receipt issue and record return disposition |
| Pharmacy | Patient prescription verification regimen and dispensing evidence | Verify prescription and record supply against assigned fulfillment authority |
| Sales | Price snapshots cart invoice discount approval and sales correction | Complete sale and publish linked commercial facts |
| Finance | Money receipts allocations credit journals payables and settlement matching | Allocate funds post balanced entries and reconcile |
| Shared platform | Provider neutral transport notifications storage and reporting infrastructure | Infrastructure contracts and delivery |
| IAM and ControlPlane | Accounts effective access tenant lifecycle plans devices registry integration as appropriate | Resolve authority and manage workspace lifecycle |

Device enrollment business policy lives in LlanPharm operations and consumes stable IAM and ControlPlane identifiers. Avoid introducing a new identity system into the client or a second tenant registry. Context names and folder keys are to be finalized before coding.

## Layer and code conventions

Domain defines aggregates value objects invariants and repository and unit of work contracts. Application owns feature requests validation operations and orchestration. Persistence implements the context contracts with explicit EF configurations. Infrastructure adapts external providers and hosted workers. APIs enforce permissions and tenant and branch authority. UI code accesses published contracts rather than raw repositories.

Follow Features context feature ownership in every relevant layer. Use System.Text.Json namespace using directives short type names cancellation tokens and injected TimeProvider. Capture an instant once per domain decision. Use decimal quantities and money with explicit units currency and rounding. Use appropriate indexed maps queues or sets for measured hot paths rather than inventing replacements for proven libraries. Never use async void sync over async or per request HttpClient allocation.

Target the latest stable supported .NET and C# release at implementation with .NET 10 as the minimum. The template currently targets .NET 10; DEC 16 requires an explicit compatibility review if the current release differs. Cloud dependencies begin with the template approved MediatR EF Core and MassTransit 8 baseline and require license review. The client does not inherit backend Identity EF provider adapters or cloud credentials through shared assemblies. Client compatible calculation code belongs in a deliberately dependency limited library. Server validators must independently enforce their contracts.

## Local client storage

Propose IndexedDB behind a typed storage boundary. Its transaction groups local invoice dispensing stock allowance consumption payment allocation audit and outbox records. Storage completion must be awaited before the application reports success. Request persistent storage where supported measure available quota and handle denied persistence and quota failures explicitly.

An installed PWA is still browser managed. Local commits do not guarantee survival of deliberate site data deletion disk failure or device loss. Determine required recovery tolerance with the pilot. If browser persistence cannot satisfy it validate an alternate client storage container rather than conceal the limitation [SRC 05].

Each enrollment binds an installation epoch tenant, branch, and device and user policy. No offline tenant switching. Separate local datasets are insufficient on their own if the same origin or profile can access them; the client must enforce enrollment and local session boundaries. Clear a dataset only after verified synchronization and authorized decommissioning.

## Stock authority and local transaction

Use central grants of finite stock selling authority by tenant, branch, location, product, and batch. The cloud subtracts granted quantity from generally allocatable quantity. Each local commit consumes its grant once. Other online and offline consumers cannot use that grant.

A client purchase is represented by one immutable local sale operation and its related facts. The IndexedDB transaction consumes eligible quantity updates local projections establishes the invoice and tender allocation appends the audit record and enqueues the operation. Printing happens afterward. Reprinting refers to the existing operation.

Scarce prescription and payment balances need equivalent exclusive ownership or an online restriction. Quantity quotas alone cannot prevent duplicate fulfillment of a prescription at different disconnected tills. Stock may exist physically in a shared location; a grant is selling authority rather than a physical transfer.

## Cloud transaction and eventual effects

The synchronization receiver authenticates device and envelope scope performs bounded structural checks and durably records the envelope and deduplication key. Domain processing consumes the original grant and writes sales inventory and dispensing facts under a defined local database transaction or a durable coordinated workflow. Do not achieve this by direct access to another context's repositories.

Propose one cloud database for the first stamp and an explicit checkout coordinator exposing named context operations with shared transaction participation. This is a proposed exception boundary to be documented and architecture tested before implementation. If shared transaction participation is unavailable use a persisted workflow with reserved authority and visible intermediate states. DEC 12 chooses the mechanism.

Append outbox events in the owning database transaction. Finance and fiscal adapters process committed facts idempotently. A sale must expose Pending accounting or Pending fiscal processing when those effects are incomplete. Do not describe eventual postings as an atomic provider transaction. Network calls never run inside a held stock or checkout database transaction.

## Concurrency and ordering

Use optimistic tokens conditional updates uniqueness constraints and narrow indexed lock scopes. Lock scarce rows in deterministic order such as tenant location product batch grant. Keep transactions short and retry recognized transient conflicts with bounded backoff and the same operation ID.

Device sequence establishes per installation order. Client timestamps are evidence rather than central ordering authority. UTC captured received and posted instants remain distinct. A restored browser snapshot must not revive already consumed grant authority. Registration epochs server watermarks and an online recovery procedure fence old installations; an offline browser cannot reliably defend itself against a privileged local rollback.

## Reporting and integration

Use read projections for branch and chain dashboards. Every view exposes its data cutoff incomplete device count and pending exceptions. Treat offline unreported sales as unknown rather than zero.

Payment fiscal and terminology adapters remain provider specific behind stable application contracts. Secrets stay server side. Fiscal identity is mapped to legal entity branch device and provider registration rather than assuming one fiscal account per SaaS tenant. Provider acceptance is recorded separately from simulated tests.

## Deployment and extension

Use the selected StarterTemplate database provider for the cloud. PostgreSQL is proposed; SQL Server is an alternative and Both requires a real downstream requirement. Do not duplicate cloud provider migrations in the client store. Use private object storage for prescriptions KYC and exports with distinct classification and retention.

Apply expand and contract server changes compatible with supported old clients. PWA updates require schema migration pending work preservation a visible update policy and recovery. Native mobile customer ordering and LlanHealth integrations can later consume explicit APIs without changing tenant identity or pharmacy ownership.

## Design consequences

This architecture preserves one product codebase and shared .NET skills but adds a distributed consistency problem at every till. Stock allocations can reduce sale availability during outages. Offline users cannot receive instant revocations or recalls. These are accepted physical constraints. The owner confirmed a maximum offline window of 12 hours per working shift on 30 November 2026; other tolerances and professional/freshness policies remain open for review. The current [signed-allocation milestone](../development/signed-stock-allocations.md) delivers budgets and retained reservations, with consumption and staff authorization still gated.
