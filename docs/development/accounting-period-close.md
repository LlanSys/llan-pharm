# Accounting period close and financial statements (M13.7)

Phase 7 of the [accounting plan](accounting-plan.md). It covers the close checklist, closing and reopening periods, the
year-end close, the profit and loss, the balance sheet, and what every report says about its own completeness.

Engineering verification is not accountant certification. An accountant reviews the checks, the year-end entry and the
layout of both statements before live use.

## Decisions taken in this phase (17 December 2026)

| Topic | Decision |
| --- | --- |
| When a period can close | After it has ended, in order, when its checklist passes. |
| Overriding a failed check | Needs `accounting.override_close` and a reason. The failed checks are kept with the reason. Some checks can never be overridden. |
| Period 13 | Does not close on its own. It closes with its year. |
| Closing a year | Needs `accounting.close_year` and **cannot be undone**. Later corrections are journals in an open period, as auditors expect. |
| Who gets the new permissions | Only the Tenant Administrator, automatically. The Accountant template does not change: whoever overrides a control should be someone other than the person it controls. An administrator can give either permission to any role. |
| Late arrivals | Unchanged: the real date is kept and the entry posts into the first open period, flagged Late. |

## Close checklist

`GetCloseChecklistQuery` shows the checklist. Closing runs it again under the lock of the set of books, so nothing can
post between the check and the close.

| Check | Can be overridden |
| --- | --- |
| The period has ended | No |
| Earlier periods are closed (period 13 of the year before does not hold up January) | Yes |
| No stock movement, sale or settlement dated by the period end is waiting or refused | Yes |
| No draft dated by the period end: journals, supplier documents and payments, customer receipts, cash transactions, stock write-downs, VAT adjustments and settlements, fixed assets and their disposals | Yes |
| Stock, payables, receivables and deposits, and VAT agree with their control accounts | Yes |
| No [depreciation](accounting-fixed-assets.md) is due for the period, and the fixed asset register agrees with the ledger (M13.8) | Yes |
| Each active bank and M-Pesa account has a statement up to the period end, with no unmatched statement line and no difference | Yes |
| VAT without a posted settlement | Advice only |

Ledger lines the bank has not shown yet, such as a late cheque, are normal and do not hold up a close. An account never
used by the period end is skipped.

The stock check compares the position **now**, because the valuation keeps no history by date. The others are as at the
period end.

Closing a year adds these checks, none of which can be overridden: periods 1 to 12 are closed, earlier years are closed,
period 13 is open, and the posting role `retained-earnings` points to an active equity account. A balance left in opening
balance equity is advice only.

## Year-end close

In one transaction:

1. One journal (source kind `YearEndClose`, dated 31 December, in period 13) brings every income and expense account to
   zero against retained earnings. It does so branch by branch, so each branch stays in balance. It is built from
   balances, so an account or branch that was made inactive still closes. A year without activity gets no journal.
2. All thirteen periods become **Locked** and the year records who closed it, when, and the closing journal.
3. The next fiscal year opens if it is not open yet, so that late arrivals have somewhere to go.

Accounting does not reverse the closing journal, reopen a locked period, or open a year before a closed one.

## History

`PeriodEvent` records every close, reopen and year close: who, when, the reason, and the checks that failed. Rows are
only ever added. Periods closed before this phase have no events.

## Statements

**Profit and loss** takes one period of a year and shows four columns: the period, the period before, the year to date,
and the year before to the same period. It goes by the period a journal was posted in. Period 13 therefore shows only the
year-end adjustments, and its year to date is the whole year. The closing journal is left out, so a closed year still
shows its figures. Cost of sales is every expense account under the same top heading as the cost-of-sales account.

**Balance sheet** shows balances on a date beside 31 December of the year before. Profit that no year-end close has moved
yet appears as two lines without an account: the year to date, and earlier years not yet closed.

**Branch views** hold only lines tagged with the branch. The profit and loss says how much profit has no branch. A branch
balance sheet need not balance, and says what is kept for the whole legal owner.

**Trial balance** can leave out the closing journal of the report's own year.

**Completeness (AT-FIN-08).** Each report states when it was run, the last journal number, and what is dated by its end
but not in it: postings waiting or refused, and drafts. It also gives late journals and the periods still open.

**CSV** files carry the same completeness lines. Numbers use a point and no thousands separator. Text that a spreadsheet
would run as a formula gets a leading apostrophe.

## API

All routes are under `api/v1/accounting`.

| Method | Route | Permission |
| --- | --- | --- |
| GET | `periods/{id}/close-checklist`, `periods/{id}/history` | `accounting.view` |
| POST | `periods/{id}/close`, `periods/{id}/reopen` | `accounting.manage_periods` |
| POST | `periods/{id}/close-override` | `accounting.manage_periods` and `accounting.override_close` |
| POST | `books/{bookId}/fiscal-years/{year}/close` | `accounting.close_year` |
| POST | `books/{bookId}/fiscal-years/{year}/close-override` | `accounting.close_year` and `accounting.override_close` |
| GET | `books/{bookId}/profit-and-loss?year&period&branchId` | `accounting.view` |
| GET | `books/{bookId}/balance-sheet?asAt&branchId` | `accounting.view` |
| GET | `books/{bookId}/trial-balance?from&to&branchId&beforeClose` | `accounting.view` |

## User interface

The accounting page has a **Statements and Close** area (the `StatementsAndClose` component) with three tabs: Profit And
Loss, Balance Sheet, and Periods And Close. The Periods tab moved here from the Ledger area. The trial balance stays in
the Ledger area.

## Database guards

Migration `AccountingPeriodClose` adds `PeriodEvent`, the closing columns of `FiscalYear`, and three triggers:

- a journal cannot become posted in a period that is not open;
- a locked period cannot change;
- a `PeriodEvent` cannot change.

They act on inserts and updates, not deletes, so the demo reset still works.

IAM `PeriodClosePermissions` adds the two permissions and their actions. Control plane `PeriodCloseCatalogue` adds their
catalogue entries, which make them available to workspaces with the Accounting module. No role template changes. The
Tenant Administrator role is topped up automatically within about five minutes of the API starting.

## Not included

- The cutoff of each till and offline device. Tills do not exist yet (M10, M11), so reports cannot say which device has
  not synchronized. AT-FIN-08 stays partial until then.
- A cash flow statement and statutory formats.
- Printable statements. CSV is the only export.

## Verification

- `PeriodCloseTests` (unit): what a reason may override, the closed year and locked period, the profit and loss columns,
  and CSV quoting.
- `AccountingPeriodCloseTests` (integration): a blocked close, the override and its permission, the kept history, the
  checklist and cutoff with a refused sale and a bank without a statement, workspace isolation, the whole year-end close
  with both statements before and after it, a late arrival from a locked year, and the database guards.

Test counts and the browser check are in the pull request.
