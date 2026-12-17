# Accounting ledger core (M13.1)

Phase 1 of the [accounting plan](accounting-plan.md). It adds the `Accounting` bounded context: one set of books per legal
owner, a pharmacy chart of accounts, fiscal periods, balanced journals with maker-checker, the posting contract that
later modules use, and the trial balance and account enquiry. Payroll and HR are out of scope; salaries reach the ledger
only as summary journals prepared elsewhere.

Requirements served in part: SRS-FIN-01 (balanced, idempotent journals from source occurrences), SRS-FIN-04 (account
mappings, period locks, correction links, late-arrival policy), SRS-FIN-08 (trial balance) and SRS-PUR-07 (the ledger
side of opening balances). Stock valuation, the posting queue, tax, payables, receivables and bank work follow in later
phases.

## Model

| Entity | Purpose |
| --- | --- |
| `AccountingBook` | One per legal owner (unique), in the owner's currency (KES). Holds the journal number sequence. |
| `LedgerAccount` | Code, name, type (Asset, Liability, Equity, Income, Expense), optional header parent, control flag, branch-required flag, active flag, optional system key. Headers take no postings. |
| `FiscalYear`, `FiscalPeriod` | January to December, twelve calendar-month periods plus period 13 on 31 December for year-end and audit adjustments. Periods are Open, Closed or, after the [year-end close](accounting-period-close.md), Locked for good. |
| `Journal`, `JournalLine` | Header with source kind and source occurrence key, transaction date, posting date, period, late and adjustment flags, preparer, poster and reversal links. Lines carry account, branch, one-sided positive amount (2 decimals) and narration. |
| `PostingRoleMapping` | Maps a posting role (for example `inventory`, `vat-output`, `cash-on-hand`) to an account of the book. Subledgers post to roles, never to account codes. |

All tables live in the `accounting` schema with their own migration history (`__EFMigrationsHistory_Accounting`), are
tenant-filtered and use composite `(TenantId, Id)` keys and foreign keys. Accounting reads legal owners and branches
through the Operations-owned `IOperationsDirectory` contract and never writes Operations data.

## Rules and where they are enforced

| Rule | Domain / handler | Database |
| --- | --- | --- |
| Debits equal credits, at least two lines, each line one-sided, positive, at most 2 decimals | `Journal.BalanceError`, `Journal.Post` | `CK_JournalLine_OneSided`; deferred constraint triggers `TR_Journal_Balanced` and `TR_JournalLine_Balanced` refuse to commit an unbalanced posted journal |
| A posted journal never changes; corrections are linked reversals | `Journal` has no edit after posting | `TR_Journal_Immutable` and `TR_JournalLine_Immutable` refuse updates to posted content |
| Maker-checker for manual and opening journals | `PostJournal` refuses the preparer | `CK_Journal_MakerChecker` (`PostedBy <> CreatedBy`) |
| One journal per source occurrence | `SubmitPosting` returns the existing journal for an exact replay and refuses the same key with different content (date, narration or any line) | Unique `(TenantId, BookId, SourceKind, SourceKey)` |
| Control accounts take subledger postings only | `LineError` refuses them on manual journals | — |
| Branch required on income, expense, cash-on-hand, inventory and branch fixed-asset accounts; branch must be an active branch of the book's legal owner | `LineError` | — |
| Journal numbers are gapless per book in posting order | `AccountingBook.TakeJournalNumber` under a per-book advisory lock | Unique filtered `(TenantId, BookId, Number)` |

Every write runs in one transaction under `pg_advisory_xact_lock` on `LP:Accounting:{tenant}:{book}`; book creation
locks the tenant. Discarded drafts are kept for the audit trail. Journals, lines, periods and mappings are retained
facts without delete endpoints.

### Periods and late arrivals

- A manual or opening journal must fall in an open period; a closed period refuses it until someone with
  `accounting.manage_periods` reopens the period with a reason (kept on the period).
- A year-end adjustment posts into period 13 on 31 December.
- A subledger posting (`SubmitPostingCommand`) for a closed period keeps its real transaction date and posts into the
  first later open period, on that period's first day, flagged **Late**. This is the approved late-arrival policy.
- Fiscal years open consecutively. A year cannot open before one that is closed.
- Since M13.7 a period closes only after it has ended and its [checklist](accounting-period-close.md) passes or is
  overridden.

## Posting contract

`SubmitPostingCommand(PostingRequest)` is the only way later modules post. A request names the legal owner, source
kind, source occurrence key, transaction date, narration and lines by posting role with optional branch. Accounting
resolves the owner's book and the role mappings, applies the branch and period rules and posts at once (no second
person for system postings). Phase 2 adds the posting queue and the exceptions view around it.

## Chart template

`PharmacyChartTemplate` seeds every new book: 1000 Assets (cash on hand and till float per branch, bank, M-Pesa paybill
and till clearing, card clearing, trade and scheme receivables, inventory, VAT input, prepayments, fixed assets and
accumulated depreciation), 2000 Liabilities (trade payables, GRNI, VAT output and payable, customer deposits, accruals,
payroll liabilities for external summaries), 3000 Equity (owner capital, retained earnings, current-year earnings,
opening balance equity), 4000 Income (medicine sales by tax class, non-medicine sales, dispensing fees, discounts
allowed, other income), 5000 Cost of sales (cost of goods sold, stock losses by cause, write-down, stocktake variance,
supplier discounts) and 6000 Operating expenses. Twenty-two posting roles are mapped. The chart is editable afterwards;
account type and code do not change once created.

## Access

- Module key `accounting` (`DeployedModuleManifest`, `ModuleDefinitions` row depending on `core`). Without the module
  every endpoint answers 403 and the navigation entry is hidden.
- Permissions: `accounting.view`, `accounting.configure`, `accounting.prepare_journals`, `accounting.post_journals`,
  `accounting.manage_periods`. IAM keys take one action segment, so the plan's dotted names became these. The
  **Accountant** role template bundles all five; split preparer and poster roles when two people share the work.
- All endpoints are under `api/v1/accounting`, need the chain-administration policy (MFA) and a permission each.

## UI

One page, `/accounting` (sidebar **Accounting**), with a set-of-books selector and tabs: Journals (draft, post,
discard, reverse; lines expand in place), Trial Balance (opening, period and closing columns, optional branch filter),
Account Enquiry (running balance, 500-line page), Chart Of Accounts (accounts and posting roles; edits need
`accounting.configure`). Periods moved to the [Statements and Close](accounting-period-close.md) area in M13.7. Opening books for a legal owner
appears at the top for users with `accounting.configure`. Configuration stays on this page for Phase 1 instead of the
Admin Center split the plan proposed; it moves when payables and bank screens arrive.

## Demo data

Demo reset runs `OperationsDemoFixture` then `AccountingDemoFixture` on the reserved demo workspace only. The first
ensures the fictional legal owner *Mwangaza Community Pharmacy Ltd (fictional demo)* with branches Westgate Road and
Riverside. The second rebuilds the books from nothing: chart, current-year periods, a posted opening journal
(KES 2,827,000 each side), posted branch rent and licence journals, and one accrual draft waiting for a second person.
Entering the demo now also enables the Accounting module. All names and figures are invented.

## Who prepared and posted

Accounting rows store actor ids. Responses keep them (`CreatedBy`, `PostedBy`), because the page uses them to stop someone
posting their own draft, and add the display name beside each (`CreatedByName`, `PostedByName`, and `KraConfirmedByName` on
tax codes). The names come from IAM's `IAccountDisplayNames`, so `accounting.view` is enough to see them. The page shows
"you" for the signed-in user and "Unknown user" for an id the workspace does not know, never the id.

## Operations and deployment

- Connection string `AccountingConnection` (falls back like the other contexts); migration bundle `efbundle-accounting`
  in both deploy workflows; `provision-isolated-stamp.ps1` and `setup-local-platform.ps1` include the context.
- `TenantDatabaseReadiness` checks the Accounting schema before a workspace moves to a destination database.
- Migrations: `AccountingLedgerCore` (Accounting), `AccountingPermissions` (IAM seeds) and `AccountingModule`
  (ControlPlane seeds).

## Verification

Run on 2026-12-13 against disposable PostgreSQL (Testcontainers):

- Unit `LedgerInvariantTests` (10): periods including the leap-year February and period 13, balance rules, posting
  into open periods of the own book only, frozen posted journals, single reversal, reopen with reason, account type
  normal sides.
- Integration `AccountingTenantIsolationTests` (4): tenant isolation, module and permission denial, MFA; maker-checker,
  unbalanced, missing-branch, control-account, header and foreign-branch refusals, reversal once; closed-period refusal,
  late subledger posting into the next period, exact replay returning the same journal and changed replay refused,
  reopen with reason; trial balance totals, branch filter, account enquiry balances and the database refusing an
  update to a posted line.
- `WorkspaceOnboardingSupportTests.DemoResetEndsDemoSessionsWithoutChangingCustomerNavigation` now also checks that a
  second demo reset rebuilds exactly one balanced set of demo books.
- Architecture: new context registered in persistence layering, migration guardrail and context-dependency rules.

Full Release run: API and Blazor builds succeeded; 436 unit, 76 architecture and 201 integration tests passed (1 skipped, browser acceptance excluded as in CI). The `/accounting` page compiles in Release; it has not yet been
exercised in a browser against the local stack.

## Remaining gates

Phase 2 onward per the plan: posting queue and exceptions (SRS-FIN-03), moving-average valuation (SRS-FIN-02), tax codes
and eTIMS data design, payables and receivables, bank reconciliation, fixed assets, year-end close and Locked periods,
profit and loss and balance sheet. Accountant review of the chart and the late-arrival policy with a real pilot remains
open.
