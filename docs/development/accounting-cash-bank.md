# Accounting cash and bank (M13.5)

Phase 5 of the [accounting plan](accounting-plan.md). It covers registered bank, M-Pesa and branch cash accounts;
receipts, payments and transfers; CSV statement import; matching; and the bank reconciliation. Live bank feeds are out
of scope. Till cash-ups, M-Pesa and card settlement come with M10 and M11.

Engineering verification is not accountant certification. An accountant reviews the workflow, the account setup and
the reconciliation before live use.

## Decisions taken in this phase (16 December 2026)

| Topic | Decision |
| --- | --- |
| Registered accounts | One cash account is one asset ledger account, or one branch of it when that ledger account requires a branch. Its ledger account, branch and type never change. |
| Manual journals | A registered account takes **no manual journals**, so its ledger holds only documents that can be matched to a statement. **Opening** journals are still allowed. The ledger account is not flagged as a control account, because one ledger account can be registered for some branches only. |
| Who prepares and who posts | **Maker-checker** for receipts, payments and transfers. `accounting.prepare_cash` imports, matches, and prepares and discards drafts; `accounting.post_cash` posts. The person who prepared a draft cannot post it. Registering an account needs `accounting.configure`. |
| Matching | Matching needs no second person: it changes no ledger entry and can be undone. Every match is accepted by a person; the system only suggests. |
| Statement balances | The person importing enters the period and both balances from the statement. The file must add up to them, and must follow on from what is already imported. |
| Corrections | A posted cash transaction is never altered. Prepare the opposite transaction, then match the two ledger lines with each other. |
| Supplier payments | Once a book has a registered cash account, suppliers can be paid only from an active registered one. Books without any keep the earlier rule. |
| Templates | The Accountant role template (version 3) gains both permissions. A new **Cash and bank clerk** template has `accounting.view` and `accounting.prepare_cash`. |

Not included: a signed-off reconciliation kept as a record. The report is worked out when it is run.

## Data

- **Cash account** (`CashAccount`): ledger account, branch, type (Bank, M-Pesa or Cash), name, bank account, paybill or
  till number, statement layout, active flag. It is deactivated, never deleted, and only at a zero ledger balance with
  no drafts. While registered, its ledger account stays active and keeps its branch rule.
- **Bank statement** (`BankStatement`) and lines (`BankStatementLine`): file name, period, opening and closing balance,
  and each row's date, description, reference and signed amount (money in is positive). The file itself is not kept.
- **Match** (`BankMatch`, `BankMatchItem`): the statement lines and ledger lines that are the same money.
- **Cash transaction** (`CashTransaction`): a Receipt, Payment or Transfer, and optionally the statement line it
  explains.

Every entity is a retained fact with no delete endpoint (see `AGENTS.md`, Persistence Rules). Database constraints
repeat the main rules: positive amounts, maker-checker on posting, posted transactions carry a journal, a line is in
one live match, a statement line has one live transaction, and a statement row is stored once per account.

## Workflow

1. **Register accounts** under Cash and Bank, Cash Accounts. For a bank or M-Pesa account, set the CSV layout: the
   column headings, the date format, and either one signed amount column or separate money in and money out columns.
   A status column can limit the import to completed rows. The bank and M-Pesa defaults are starting points: compare
   them with a real export.
2. **Prepare a receipt, payment or transfer** that no other subledger records. Someone else posts it.

   | Type | Debit | Credit |
   | --- | --- | --- |
   | Receipt | Cash account | Chosen account |
   | Payment | Chosen account | Cash account |
   | Transfer | Receiving cash account | Sending cash account |

3. **Import a statement.** The whole file is accepted or refused with the reason. Text above the headings and other
   columns are ignored; rows with no date, no amount or another status are skipped and counted.
   - The opening balance plus the rows must equal the closing balance.
   - The period must start inside the imported period or on the day after it, at the balance reached there.
   - Rows already imported from an overlapping export are counted, not added. If an imported line of that period is
     missing from the new file, the import is refused.
   - An account's first statement adds one line for the balance brought forward, to match with the opening journal.
   - The latest import can be voided while none of its lines is matched or drafted.
4. **Match.** Suggestions pair equal amounts that share a reference (a cheque, transfer or M-Pesa number), or that are
   each other's only candidate near that date. Several lines can be matched to several when both sides are equal, such
   as two deposits banked as one transfer.
5. **Record** a statement line the ledger does not have, such as a bank charge. The draft takes the line's amount and
   direction. Posting it also matches it.
6. **Reconcile** on a date.

## Reconciliation report

Statement balance, plus ledger lines not yet on the statement, less statement lines not in the ledger, gives the
expected ledger balance, which is compared with the ledger. Ledger lines count from their posting date, so the report
agrees with the trial balance. A match counts only when all its lines are dated by the report date, so a cheque that
cleared in April is still outstanding in the March report. The page warns when statements do not reach the report date.
A difference other than zero points at a fault to investigate.

## API

All routes are under `api/v1/accounting`. Reads need `accounting.view`.

| Method | Route | Permission |
| --- | --- | --- |
| GET | `books/{bookId}/cash-accounts` | `accounting.view` |
| POST, PUT | `cash-accounts`, `cash-accounts/{id}` | `accounting.configure` |
| GET | `cash-accounts/{id}/statements`, `cash-accounts/{id}/matching`, `cash-accounts/{id}/reconciliation?asAt` | `accounting.view` |
| POST | `cash-accounts/{id}/statements` (multipart, 2 MB, file upload rate limit) | `accounting.prepare_cash` |
| POST | `bank-statements/{id}/void` | `accounting.prepare_cash` |
| POST | `cash-accounts/{id}/matches`, `bank-matches/{id}/undo` | `accounting.prepare_cash` |
| GET | `books/{bookId}/cash-transactions?cashAccountId&status` | `accounting.view` |
| POST | `cash-transactions`, `cash-transactions/{id}/discard` | `accounting.prepare_cash` |
| POST | `cash-transactions/{id}/post` | `accounting.post_cash` |

Statement files are uploaded as multipart, which the request log never records, and account numbers are redacted from
it.

## User interface

The accounting page has a **Cash and Bank** area (the `CashAndBank` component) with five tabs: Cash Accounts; Receipts,
Payments And Transfers; Statements; Matching; and Reconciliation. Posting and voiding ask for confirmation first.

## Migrations

- Accounting `AccountingCashAndBank`: the six tables and their indexes. Journal tables are unchanged.
- IAM `CashPermissions`: the two permissions and their actions.
- Control plane `CashCatalogue`: the catalogue entries, the Accountant template version 3 and the Cash and bank clerk
  template. EF warns about possible data loss on the template's permission array update; the column is rewritten with
  the old keys plus the new ones and nothing is lost.

After deployment, existing roles gain the new permissions in this order:

1. The workspace's Tenant Administrator role is topped up automatically within about five minutes of the API starting
   (`WorkspaceAdministratorAccessWorker`).
2. The administrator then re-applies the Accountant template to the existing Accountant role (Admin Center, Identity &
   Access, Apply Template).

## Verification

- `CashTests` (unit): reading bank and M-Pesa files, refusals, repeat detection, suggestions, matches, transactions.
- `AccountingCashTests` (integration): registration rules, the manual journal refusal, maker-checker, the supplier
  payment rule, import checks, voiding, matching, recording a charge, the report on two dates, and workspace isolation.

Test counts and the browser check are in the pull request.
