# Accounting module plan (M13)

Status: **plan approved by the owner on 12 December 2026; Phases 1 to 7 merged; Phase 8 built** (see the phase sections). Scope is accounting only: no payroll
and no HR. Engineering verification is not accountant or tax certification; named accountant and tax-owner review
remains a separate acceptance gate before live use or filing.

Requirements served: SRS-FIN-01/02/03/04/05/08, SRS-PAY-10 (ledger side), SRS-PUR-04/05/06/07 (ledger side), and the
data design for SRS-FIN-06/07. Design source:
[04 Domain and data, Accounting model](../planning/04-Domain-and-Data.md#accounting-model). Milestone row:
[09 M13](../planning/09-Delivery-and-Decisions.md#current-delivery-checklist).

## Decisions (approved 12 December 2026)

| ID | Decision |
| --- | --- |
| DEC 06 | Moving weighted average cost per legal owner and product, in base units. FEFO governs only which batch is picked, never cost. One average per legal owner, so every branch values a product at the same cost and transfers never change cost. |
| DEC 14 (part) | One set of books per `LegalOwner`, functional currency KES only. Fiscal year January to December, twelve monthly periods plus a period 13 for year-end and audit adjustments. A foreign-currency invoice is entered at its KES amount with the original amount as a note; FX revaluation is out of scope. |
| Multi-branch | Branches are part of the books from the first phase. Branch is a required dimension on income, expense, inventory and cash lines; reports run per branch and per legal owner. Branches are not separate books. |
| Order | Accounting core starts before M10/M11/M12 (reordered in 09). Modules built later post through the contract built here. |
| VAT | Every product carries an explicit tax code; there is no silent default. The applied code, rate and rounding are snapshotted on each line. The Kenya template (16%, zero-rated, exempt, out of scope) is offered at setup and reviewed by the tax owner before live use. |
| Late arrivals | Keep the real transaction date. Never post automatically into a closed period: post to the first open period, flagged late. Posting into an earlier period needs a permission-gated, audited reopen. |

## What exists today

| Area | State in code | Consequence for accounting |
| --- | --- | --- |
| Legal entities, branches | `LegalOwner` (Operations, KES) and Operations branches with stock locations | One book per legal owner; branch dimension from branches |
| Stock | `StockDocument` kinds `Opening` and `Adjustment` (maker-checker posting), `StockMovement` with batch and `BaseUnitCost` (opening lines only), transfers, stocktake, offline consumption, `InventoryEvent` feed | Stock postings can be built and tested now |
| Sales / checkout | Not built (M10). Till consumption entries are not sales | Sales posting is a contract plus synthetic tests until M10 |
| Customer payments, M-Pesa, settlement | Not built (M11). `Shared/Payments/PaymentRecord` is the inherited SaaS billing record, not pharmacy money | Customer receipts are recorded in Accounting until M11 supplies them |
| Suppliers, orders, goods receipts | Not built (M12) | Supplier accounts and expense invoices start in Accounting; stock invoices wait for M12 receipts |
| Tax, fiscal | None | Accounting owns tax codes; eTIMS data fields designed here |

## Roadmap changes recorded in 09 with Phase 1

- M13 accounting core starts now, before M10/M11/M12.
- **M12 follows the accounting core** and carries supplier invoices for stock: goods receipt, goods received not invoiced
  (GRNI), invoice-to-receipt matching. Before M12, Accounting accepts supplier invoices for expenses only, because a
  stock invoice without a goods receipt would add value with no quantity and break the inventory reconciliation.
- **Customer invoices are issued by sales (M10)**, not by Accounting: a credit or scheme-covered sale creates the
  receivable. One fiscal path only.
- **Live eTIMS submission moves forward** from M14 to follow M10 directly. The eTIMS data design is in Phase 3 here.

## Architecture

- New bounded context **`Accounting`** in every layer (`Features/Accounting/...`), with its own
  `AccountingDBContext` / `AccountingPostgreSqlDBContext`, its own PostgreSQL migration history and
  `IAccountingUnitOfWork`. Tenant-filtered, PostgreSQL only.
- New module key **`accounting`** in `DeployedModuleManifest` with its pages, a `ModuleDefinitions` row depending on
  `core`, and permissions granted to the Tenant Administrator through `IWorkspaceAdministratorAccess`
  ([module rollout](../architecture/module-rollout.md)). Disabling the module denies its APIs and hides navigation.
- Accounting never writes Operations data. It reads legal owners, branches and stock source occurrences through
  Operations-owned reader contracts and keeps its own cursor. A source fact commits first; its accounting effect follows
  and is visible as pending until posted (FIN-03). No cross-context transaction.
- **Posting contract** (Phase 1): a module submits a posting request (source kind, source occurrence key, book,
  occurrence time, branch, lines by posting role, amounts, optional party and tax snapshot). Accounting resolves roles
  to accounts through mappings, validates and posts. Every later phase and module uses this contract.
- Ledger configuration (chart, mappings, tax, periods, bank accounts) lives in LlanPharm's own **Admin Center**; daily
  work (journals, payables, receivables, bank, reports) lives in a **Finance** navigation group. Nothing goes into
  StarterTemplate. *Phase 1 as built:* one `/accounting` page holds both, with configuration tabs gated by
  `accounting.configure`; the split happens when payables and bank screens arrive.

### Ledger rules (all phases)

- **Journal**: header (book, number, source kind, source occurrence key, transaction date, received time, posting
  date, period, mapping/policy version, status, late flag, narration, maker, checker) and lines (account, debit,
  credit, branch, optional party, optional tax snapshot, narration). Amounts `numeric(18,2)`; quantities and unit costs
  keep six decimals in the subledgers.
- Debits equal credits; each line is one-sided and positive; at least two lines. Enforced in the domain and by a
  database check on posting.
- **Branch dimension**: required on lines to income, expense, inventory and cash accounts; optional on other balance
  sheet lines.
- **Idempotency**: unique (tenant, book, source kind, source occurrence key). A replay returns the existing journal
  (AT-FIN-01).
- **Immutability**: a posted journal is never edited or deleted; corrections are linked reversals plus a new journal.
  Journals and lines join the AGENTS.md list of retained facts without delete endpoints.
- **Maker-checker** for manual journals: the poster must differ from the preparer. Automatic postings record the
  system actor and the source actor.
- **Control accounts** (inventory, payables, receivables, VAT, bank under reconciliation) accept postings only from
  their subledger, never from a manual journal.

## Phases (one PR each)

Each PR: build, unit, architecture and PostgreSQL integration tests run locally and listed in the PR body; 09 and 08
updated; a development record under `docs/development/`; fictional data in the Demo tenant only.

### Phase 1: Ledger core

Status: built on `feat/accounting-ledger-core`; see the [development record](accounting-ledger-core.md).

- Account types Asset, Liability, Equity, Income, Expense with normal balances; code, name, optional parent (headers
  take no postings), active/inactive, control flag, branch-required flag.
- A seeded **pharmacy chart template**, applied per legal owner on request and then editable:
  - 1000 Assets: cash on hand per branch, till float per branch, bank, M-Pesa paybill and till clearing, card
    clearing, trade receivables (control), scheme receivables (control), inventory (control), VAT input (control),
    prepayments, fixed assets and accumulated depreciation.
  - 2000 Liabilities: trade payables (control), GRNI, VAT output (control), VAT payable, customer deposits, accruals,
    payroll liabilities (for externally prepared payroll summaries).
  - 3000 Equity: owner capital, retained earnings, current-year earnings (system), opening balance equity.
  - 4000 Income: medicine sales (by tax class), non-medicine sales, dispensing/professional fees, discounts allowed
    (contra), other income.
  - 5000 Cost of sales: cost of goods sold, stock losses (expiry, damage, theft), stock write-down, stocktake variance,
    supplier discounts received.
  - 6000 Operating expenses: rent, utilities, licences and PPB fees, bank and M-Pesa charges, transport, repairs,
    depreciation, salaries and wages (summary journals only), sundry.
- Fiscal years with periods 1-12 plus period 13; states Open, Closed (reopenable by permission with reason), Locked
  (after year-end). Period 13 accepts manual adjustment journals only.
- **Posting contract** and its posting-role mapping table (initial roles for opening balances and manual use).
- **Manual journals**, kept narrow: draft, post (maker-checker), reverse. Used for opening balances, accruals,
  prepayments and payroll summaries.
- **Opening balances**: a reviewed opening journal against opening balance equity (SRS-PUR-07, ledger side).
- Reports: trial balance (opening, movement, closing) for a legal owner or one branch; account enquiry with running
  balance.
- Permissions: `accounting.view`, `accounting.configure`, `accounting.prepare_journals`, `accounting.post_journals`,
  `accounting.manage_periods` (permission keys take one action word, so the dotted names first proposed changed).
- Demo: fictional legal owner with two branches, template chart, an opening journal and two manual journals.

### Phase 2: Stock valuation and postings

Status: merged (PR #18); see the [development record](accounting-stock-valuation.md). Decided
while building: adjustments carry a required reason code that picks the loss account; NRV write-downs are maker-checker
in Accounting; transfers post through a new stock-in-transit account (1320) because issue and receipt are separate
events; offline consumption is valued and held, posting with the sale in M10; receipts credit GRNI until payables exist.

- **Posting queue** with statuses Pending, Posted, Failed (sanitized reason), Ignored-by-policy, and retry. Finance →
  Posting Exceptions shows Pending and Failed items (AT-FIN-03). A missing mapping, a closed period or an unknown cost
  fails the item visibly.
- **Valuation subledger** per legal owner and product: quantity, value, moving average, separate from FEFO
  (FIN-02). Branch stock value is branch quantity times the legal owner's average.
- **Cost rules**: an increase with a cost updates the average. An increase without a cost (today's adjustments) takes
  the current average. With no average yet, or when on-hand would go negative, the posting goes to the exception
  queue instead of guessing. Free goods add quantity at zero cost (in M12).
- Postings:

  | Source | Debit | Credit |
  | --- | --- | --- |
  | Opening stock document posted | Inventory (branch) | Opening balance equity |
  | Adjustment decrease, by reason (expiry, damage, loss) | Stock loss for the reason (branch) | Inventory (branch) |
  | Adjustment increase | Inventory (branch) | Stocktake variance (branch) |
  | Stocktake variance posted | Variance / Inventory by sign (branch) | Inventory / Variance |
  | Transfer between branches, one legal owner | Inventory (receiving branch) | Inventory (sending branch); nets to zero, no revenue (AT-FIN-02) |
  | Transfer between legal owners | Refused until a rule is approved | |
  | Write-down to net realisable value (near-expiry, damaged) | Stock write-down (branch) | Inventory (branch) |
  | Offline consumption | No journal on its own; cost of sales posts with the sale (Phase 6 / M10) | |

- Reports: stock valuation by product, branch and legal owner, reconciled to the inventory control account.

### Phase 3: VAT and the eTIMS data design

Status: built on `feat/accounting-vat-etims`; see the [development record](accounting-vat-etims.md). Decided on 14
December 2026: product classification is kept in Accounting per set of books (the catalog is not changed); VAT
settlement and VAT adjustments are maker-checker documents, and adjustments are the only manual route into the VAT
control accounts; the template's KRA tax types are filled but marked unconfirmed until the tax owner confirms each one.
Sales posting roles by tax class (4100/4110/4120/4200) were added for the sales contract.

- **Tax codes** per book with effective-dated rates and rounding; Kenya template offered at setup. Each catalog product
  gets an explicit code; an unclassified product blocks posting (AT-FIN-05).
- **Tax snapshot** on every taxed line: code, rate, rounding and computed tax. Rate changes never rewrite posted lines.
- **Input VAT recoverability** flag per purchase tax code. Apportionment between taxable and exempt supplies is a
  manual journal reviewed by the tax owner.
- **eTIMS data design** (no live submission): a KRA tax-type mapping per tax code (confirmed against the eTIMS
  specification), product item classification fields, fiscal reference fields and original-document links on sales
  invoices and credit notes, and the supplier's eTIMS invoice number on supplier invoices (needed to claim input VAT).
- VAT settlement journal (output less recoverable input to VAT payable); VAT summary report per period, reconciled to
  the VAT control accounts. Return-filing format is not built.

### Phase 4: Payables

Status: merged; see the [development record](accounting-payables.md). Decided on 14
December 2026: invoices, credit notes and payments are maker-checker documents with their own permissions
(`accounting.prepare_payables`, `accounting.post_payables`); a supplier's payables control account is fixed when the
supplier is created; allocations are separate rows that count once their source is posted; the Accountant template
moves to version 2 and a Payables clerk template is added.

- **Supplier accounts** (name, KRA PIN, terms, default expense account, payables control). M12 references them by
  identifier.
- **Expense invoices**: lines to expense accounts with branch, tax snapshot and supplier eTIMS invoice number. Approve
  and post: Dr Expense, Dr VAT input (if recoverable), Cr Trade payables.
- **Credit notes** linked to the original invoice, which is never altered (AT-PUR-06).
- **Supplier payments** from bank, cash or M-Pesa accounts, allocated to invoices; partial payments and advances.
- Reports: supplier statement, aged payables (current, 30, 60, 90+), payables reconciled to the control account.
- Stock invoice lines, GRNI and invoice matching are delivered with **M12** using this phase's supplier, invoice and
  posting model (SRS-PUR-04/05).

### Phase 5: Cash and bank

Status: merged; see the [development record](accounting-cash-bank.md). Registered
accounts take no manual journals; receipts, payments and transfers need a second person to post
(`accounting.prepare_cash`, `accounting.post_cash`); statements must add up and follow on; the Accountant template moves
to version 3 and a Cash and bank clerk template is added.

- Bank, M-Pesa paybill/till and branch cash accounts as registered cash accounts linked to GL accounts; transfers
  between them (banking takings, float top-ups).
- **Statement import** (CSV; bank and M-Pesa statement layouts configured per account), matching with suggested
  matches, creating bank charges or receipts from unmatched lines, and a reconciliation report: statement balance,
  unmatched items, ledger balance. Live bank feeds are out of scope.

### Phase 6: Receivables core and the sales and settlement contract

Status: merged (M13.6); see the [development record](accounting-receivables.md). Sales and
settlements are recorded first and retried until they post; customer documents come only from sales; receipts, deposits
and refunds need a second person to post (`accounting.prepare_receivables`, `accounting.post_receivables`); the
Accountant template moves to version 4 and a Receivables clerk template is added. Both contracts are verified with
synthetic occurrences until M10 and M11 exist.

- **Customer accounts** for credit customers and insurance/medical schemes (including SHA), with credit limits and
  terms. Walk-in cash customers have no accounts.
- **Receipts** with allocation, partial and unallocated receipts, customer deposits; customer credit notes linked to
  their invoice. Statements, aged receivables, receivables reconciled to the control account.
- **Sales posting contract** for M10: Dr Cash / M-Pesa clearing / card clearing / Receivable (patient co-pay and
  scheme share as separate lines), Cr Sales by tax class, Cr VAT output; Dr COGS, Cr Inventory at moving average, all
  by branch. **Settlement contract** for M11: Dr Bank, Dr provider fees, Cr clearing (AT-PAY-10). Both verified with
  synthetic occurrences, including replay posting once (AT-FIN-01). Customer invoices themselves are created by M10.

### Phase 7: Period close and financial statements

Status: merged; see the [development record](accounting-period-close.md). Overriding a
failed check needs `accounting.override_close` and closing a year `accounting.close_year`; neither is in the Accountant
template. A closed year cannot be reopened. Till and device cutoffs wait for M10 and M11.

- **Close checklist** per period and legal owner: no Pending or Failed postings dated in it; inventory, payables,
  receivables, VAT and reconciled bank accounts agree with their subledgers; no draft manual journals. Close is
  blocked with reasons until it passes, or overridden by permission with a recorded reason.
- **Late arrivals**: as decided above; reopen is permission-gated and audited.
- **Year-end close**: closing journal moves income and expense to retained earnings; periods 1-13 become Locked.
- **Reports**: profit and loss (period, year to date, prior-period comparison) per branch and per legal owner; balance
  sheet as at a date per legal owner (branch view for branch-tagged accounts); trial balance. Each shows cutoff and
  pending-posting counts (AT-FIN-08). CSV export.

### Phase 8: Fixed assets (light)

Status: built on `feat/accounting-fixed-assets`; see the [development record](accounting-fixed-assets.md). The cost of an
asset reaches the ledger through the bill, payment or opening balance that paid for it; registering the asset posts nothing.

- Asset register (category, branch, cost, acquisition date, useful life, residual value), straight-line monthly
  depreciation posted by a scheduled job through the posting contract, and disposal with gain or loss. Revaluation and
  impairment are out of scope.

## Out of scope

Payroll, HR, staff loans and statutory deductions (payroll prepared elsewhere is recorded as a summary journal);
budgets; live bank feeds; multi-currency revaluation; consolidation across legal owners; shared-cost allocation
between branches; statutory sign-off. Live eTIMS submission belongs to the sales milestones, not this module.
