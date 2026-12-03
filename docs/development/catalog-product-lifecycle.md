# Reviewed product lifecycle and container policies

M9.3 adds reviewed product terms to **Catalog & Stock**. Rehearse with a synthetic product and distinct catalog manager and steward accounts. A SKU, product category, formulation, manufacturer, registration reference and base stock unit identify the same commercial product throughout its lifecycle. A change in that identity needs a separate reviewed product definition.

## Revise or retire a product

Open **Product Changes** on an already approved product. Record the new description, provenance, permitted use and applicable stock rules, or propose retirement with a reason. An independent catalog approver reviews the before and after terms and records evidence. The expected version fences concurrent proposals. Rejections and both sides of an approved change remain in history. Exact request retries return the retained result.

A description or provenance correction can publish with active stock grants. Posted documents and movements keep their captured descriptions. New stock documents use the current description. Prescription approval and product-specific release rules use the exact catalog version.

Retirement and stock-policy changes wait until outstanding quantities reserved to tills are settled. A retired product remains visible in historical documents, reconciliation and governed custody. New allocations and new batches require a current product. The current barcode view excludes retired products.

## Apply expiry and container rules

- Expiry is required by default. A non-medicine product with an independently reviewed undated policy can accept a lot explicitly marked **Expiry does not apply**. The lot has a null date. The receipt and expiry screens display that state. Dated lots precede undated lots in FEFO. Medicines require expiry. Existing undated lots must be resolved before the product can switch back to required expiry. CSV opening imports continue to require dates.
- For a whole-container product the steward records the exact number of stock base units in one sealed container. A separate full supply pack can contain multiple whole containers. A proposed pack that cannot contain an integer number of whole containers is rejected. The signed till grant then limits stock uses to exact multiples. Legacy whole-container definitions need a reviewed quantity before obtaining new consumable grants.
- The opened-container setting records whether separate review may be considered. Actual opening, dating, per-container traceability and dispensing acceptance stay with the approved clinical and checkout workflows. Connected routine prescription release applies the current catalogue rules and excludes pack-restricted products pending those workflows.

Dated, unrestricted grants keep the existing signed format. A grant with an approved undated lot or a larger supply increment uses the v2 inventory policy. Current tills check the pinned signed terms, apply exact multiples while planning and committing locally, and reconcile through the same server-side checks. Older till versions recognize only v1. Reservations stay subject to existing settlement rules.

## Persistence and acceptance

The [Operations migration](../../src/Backend/Persistence/LP.Persistence/Features/Operations/Migrations/PostgreSql/20261201194632_ReviewedCatalogProductLifecycle.cs) retains review evidence, starts existing approved products at version 1 and adds optional batch expiry for eligible stock. Published clinical rules retain the exact catalog version. Stock posting and product publication share the Operations transaction and tenant lock. Downgrade after product revisions or undated usage needs reconciliation and an approved recovery plan.

## Local verification

The Release build and local till publish passed. Verification covered 345 unit tests, 72 architecture tests, 72 selected PostgreSQL and API tests, and 5 published Edge scenarios. The cases verified independent review, stale-proposal refusal, replay, old stock snapshots, retirement behind reservation settlement, new review after a catalog change, and dated and undated eligibility. The v2 browser case refused three units against a five-unit grant and picked 40 units from the dated lot before five from the undated lot. The recovery scenario reached the fixture timeout during the parallel run and passed when rerun on its own. [Product API tests](../../tests/LP.Tests.Integration/Features/Operations/StockFoundationTests.ProductLifecycle.cs) · [Till browser tests](../../tests/LP.Tests.Browser/inventory-journal-acceptance.mjs).

Signed-in catalog acceptance with the actual chain, approved opened-container procedures, checkout and supplier integrations remain open. [M9 delivery checklist](../planning/09-Delivery-and-Decisions.md#m9-delivery-slices).
