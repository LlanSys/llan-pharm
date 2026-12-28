# Accounting VAT and the eTIMS data design (M13.3)

Phase 3 of the [accounting plan](accounting-plan.md). It covers tax codes with dated rates, explicit product
classification, tax snapshots on posted lines, the VAT summary per period with its reconciliation, maker-checker VAT
settlements and adjustments, and the data eTIMS will need. Nothing is submitted to KRA. Live eTIMS submission follows
M10 sales.

Engineering verification is not tax certification. The tax owner reviews the codes, rates, classifications and KRA
mappings before live use or filing.

## Decisions taken in this phase (owner, 14 December 2026)

| Topic | Decision |
| --- | --- |
| Where product tax lives | In Accounting, **per set of books**, as dated `ProductTaxClass` rows keyed by the catalog product. The catalog in Operations is not changed. A legal owner that is not VAT-registered can classify differently. |
| VAT settlement | **Maker-checker**. One person prepares it from the period-end balances. Another person posts it, and posting is refused if the balances changed in between. |
| VAT corrections | A **VAT adjustment document**: maker-checker, with a required reason. It may post to the VAT input or output control account against an ordinary counter account. Manual journals still cannot touch the VAT control accounts. |
| KRA tax types | The Kenya template fills the commonly cited eTIMS letters (VAT16 → B, VAT0 → C, EXEMPT → A, NONVAT → D). Each code shows **"KRA mapping not confirmed"** until the tax owner confirms it. Changing the letter clears the confirmation. |

Also decided while building:
- Rates and rounding are per dated rate row. Rounding is to two decimals per line, half-up (default) or half-even.
- New sales posting roles by tax class are added to the chart: `sales-standard-rated` (4100), `sales-zero-rated` (4110),
  `sales-exempt` (4120) and `sales-non-medicine` (4200). New books get them. An existing book maps them through the
  posting-role API, which creates a missing mapping.
- `VatSettlement` and `VatAdjustment` are ledger-owned source kinds. The posting contract refuses them, along with
  `Manual`, `Opening` and `Reversal`.

## Tax data

- **Tax codes** (`TaxCode`), per book:
  - code, name and treatment (Standard, ZeroRated, Exempt, OutOfScope);
  - whether input VAT is recoverable;
  - active flag;
  - KRA tax type, plus who confirmed it and when.
  - A code is deactivated, never deleted. An inactive code refuses new postings.
- **Rates** (`TaxRate`): effective-from date, rate percent (up to four decimals) and rounding.
  - Rates are never edited. A new rate must start after the latest one.
  - The rate must fit the treatment: above 0 for Standard, exactly 0 otherwise.
- **Kenya template** (`POST books/{id}/tax-codes/kenya-template`): idempotent, and returns how many codes it added.
  All four codes start on 1 January 2021, when the standard rate returned to 16%.

  | Code | Treatment | Rate | Input recoverable | KRA (unconfirmed) |
  | --- | --- | --- | --- | --- |
  | VAT16 | Standard | 16% | Yes | B |
  | VAT0 | Zero-rated | 0% | Yes | C |
  | EXEMPT | Exempt | 0% | No | A |
  | NONVAT | Out of scope | 0% | No | D |

- **Product classification** (`ProductTaxClass`): book, product, tax code and effective-from date, plus the eTIMS item
  fields.
  - Rows are never edited. A reclassification starts after the latest row.
  - The product list comes from the Operations-owned `IOperationsDirectory.ListProductsAsync`: approved products only,
    with retired ones flagged.

## Tax snapshots and the posting contract

`PostingLine` takes an optional `PostingTax`: direction, tax code, the rate the source used, taxable amount, tax and
optionally a product. `TaxInclusive` says the tax was taken out of a price that included it; it is off by default.

**What the ledger checks** before posting (AT-FIN-05):
- the code belongs to this book and is active;
- the rate equals the code's rate in force on the transaction date;
- the tax follows the rate with the rate's rounding. When the tax was added to a net amount, it is `taxable x rate / 100`.
  When `TaxInclusive` is set, it is `(taxable + tax) x rate / (100 + rate)`, so net and tax always add back to the price.
  The first rule cannot reach every price: at 16% no net amount gives KES 70.00, while the second gives 60.34 + 9.66;
- when a product is named, its classification on that date exists and is that code. An unclassified product is
  refused; nothing is inferred from its category;
- the journal's VAT output lines equal the output tax of its taxed lines;
- the VAT input lines equal the recoverable input tax. Input VAT that can't be claimed stays in the cost line.

**What each taxed journal line stores** (`TaxSnapshot`):
- code, direction and rate;
- rounding, taxable amount and tax;
- whether the tax was recoverable;
- the product.

The snapshot is whole or empty: a database check enforces this. A later rate change never rewrites a posted line. A
replay must repeat the snapshot exactly. Reversals copy it.

**Contract change:** a posting may no longer put an amount on the VAT input or output role without the matching tax
snapshots. The Phase 1 late-arrival fixture had an untaxed 16.00 VAT line, which was removed. The VAT tests cover taxed
sales instead.

**Sign:** the side of the line gives the sign.
- Output tax on a credit line adds output tax, and on a debit line (a credit note) reduces it.
- Input tax on a debit line adds input tax.

## VAT summary, settlement and adjustments

**Summary** (`GET books/{id}/vat-summary?periodId=`):
- **By code:** taxed lines posted in the period, grouped by code, direction, rate and recoverability, net of credit
  notes.
- **Totals:** output tax, recoverable input tax, and input tax that can't be claimed.
- **Adjustments:** posted adjustments in the period.
- **Movement:** the VAT control accounts' movement in the period, leaving out settlement journals.
- **Difference** = movement − tax − adjustments, for each control account. It is zero when the ledger and the taxed
  lines agree.
- **Balances:** at the period end, before that period's own settlement, and the net payable.

**Settlement** (maker-checker): monthly periods only, never period 13, and only into an open period. One live
settlement (draft or posted) per period. The journal is dated at the period end:
- Dr VAT output (its balance);
- Cr VAT input (its balance);
- VAT payable takes the net: a credit when VAT is owed, a debit when a credit is carried.

Balances are cumulative, so an unsettled earlier month or a late posting is swept into the next settlement.

**Adjustment** (maker-checker):

| Change | VAT account | Counter account |
| --- | --- | --- |
| Output increase | Cr VAT output | Dr counter |
| Output decrease | Dr VAT output | Cr counter |
| Input increase | Dr VAT input | Cr counter |
| Input decrease (apportionment) | Cr VAT input | Dr counter |

The counter account must accept postings, must not be a control account, and must meet its branch rule. Closed periods
are refused, as for manual journals.

## eTIMS data design (no live submission)

| Fact | Where it lives now | Built with |
| --- | --- | --- |
| KRA tax type per tax code, with confirmation | `TaxCode.KraTaxType`, `KraConfirmedBy/At` | This phase |
| Item classification code, item type, packaging unit, quantity unit, origin country | `ProductTaxClass` (dated with the classification) | This phase |
| Applied code, rate, rounding and tax on every taxed line | `JournalLine` tax snapshot | This phase |
| Supplier's eTIMS invoice number (needed to claim input VAT) | Supplier invoice header | Phase 4 payables (M12 for stock invoices) |
| Fiscal invoice number, control unit or signature reference, submission state, original-document link on credit notes | Sales invoice and credit note | M10 sales, then the eTIMS integration (SRS-FIN-06/07) |

The code lists for the item fields and tax types come from the KRA eTIMS specification. The tax owner confirms them
before the integration is built. Free-text validation is limited to letters and digits of bounded length.

## Model and API

**New tables** (schema `accounting`): `TaxCode`, `TaxRate`, `ProductTaxClass`, `VatSettlement` and `VatAdjustment`,
plus nullable snapshot columns on `JournalLine`.
- Composite tenant foreign keys and restricted deletes.
- Check constraints: snapshot completeness, rate range, maker-checker, and the posted-state fields.
- A partial unique index allows one live settlement per period.
- All five tables are retained facts with no delete endpoint (AGENTS.md).

**Migration** `AccountingTaxAndVat` only adds things.

**API** (`AccountingTaxController`, existing permissions):

| Permission | What it covers |
| --- | --- |
| `accounting.view` | Lists, quote and summary |
| `accounting.configure` | Codes, rates, KRA confirmation, template, classification |
| `accounting.prepare_journals` | Prepare and discard settlements and adjustments |
| `accounting.post_journals` | Post settlements and adjustments |

**UI:** `/accounting` gains three tabs:
- **Tax Codes:** template, add code, new rate, confirm KRA, activate or deactivate.
- **Product Tax:** classify with eTIMS fields, filter to unclassified products.
- **VAT:** period summary and reconciliation, settlements, adjustments.

The journal detail response now carries each line's tax snapshot.

## Demo data

The demo reset (fixture version 3):
- applies the Kenya codes;
- classifies every demo product, with medicines EXEMPT and other goods VAT16. This is illustrative only, not tax
  advice, and the eTIMS item fields are left empty.

No taxed journals are seeded: taxed lines arrive with payables (Phase 4) and sales (M10).

## Verification

Run on 2026-12-14 against disposable PostgreSQL (Testcontainers):

- **Unit `TaxTests` (21):**
  - rounding half-up and half-even;
  - the rate and the classification in force on a date;
  - rates that fit the treatment;
  - KRA confirmation cleared on change;
  - the tax sign by line side;
  - the snapshot kept on journal lines;
  - balanced settlement lines, including a debit output balance;
  - adjustment entries;
  - settlement maker-checker.
- **Integration `AccountingVatTests` (3):**
  - **Rates and classification:**
    - the template is idempotent and a viewer is denied;
    - rates fit their treatment and only move forward;
    - an unclassified product gets no quote and cannot post;
    - wrong rate, wrong rounding, VAT line mismatch and classification on a later date are all refused;
    - an idempotent replay returns the same journal;
    - a later rate leaves the posted snapshot alone;
    - the ledger-owned source kinds are refused.
  - **VAT summary, adjustments and settlement:**
    - the summary reconciles recoverable and non-recoverable input and output tax;
    - adjustment maker-checker, plus refusals for a control-account counter and a missing branch;
    - settlement refused for period 13, for a duplicate, for the preparer posting, and for changed balances;
    - after discarding and preparing again, the settlement journal is Dr 2200 176, Cr 1410 60, Cr 2210 116;
    - the control accounts are clear in the trial balance afterwards.
  - **Tenant isolation:** every new read, write and action is refused from another workspace, and the owner's data is
    unchanged.
- **Architecture:** the new entities are listed as retained facts; one public type per file.

Full Release run: solution build (API and Blazor) succeeded; 480 unit, 76 architecture and 209 integration tests passed
(1 skipped, browser acceptance excluded as in CI). The new tabs compile in Release; they have not yet been exercised in a
browser against the local stack.

## Remaining gates

- **Tax owner review:**
  - the Kenya codes, rates and the 2021 start date;
  - every product classification;
  - each KRA tax-type letter and the eTIMS item code lists.
- **Not built yet:**
  - supplier invoices carrying the supplier's eTIMS number (Phase 4 / M12);
  - sales invoices and credit notes with fiscal references, and live submission (M10, then the eTIMS integration);
  - a VAT return-filing format.
- **Existing books:** closed by the hardening change after this phase. The Chart of Accounts tab now lists every posting
  role, flags the unmapped ones, and offers **Map Missing Roles From The Pharmacy Chart**
  (`POST books/{id}/posting-roles/complete`, `accounting.configure`). It maps each unmapped role to the chart's account,
  adds that account when the book lacks it (1320 for books opened before Phase 2), never changes a mapped role, and
  leaves a role for a person when its chart account is inactive, a heading or of another type.
- **Browser check:** the three tabs have not yet been exercised against the local stack.
