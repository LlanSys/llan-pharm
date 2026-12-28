# Accounting receivables and the sales contracts (M13.6)

Phase 6 of the [accounting plan](accounting-plan.md). It covers customer and scheme accounts, receipts, deposits,
refunds and allocations, the receivables reports, and the two contracts through which sales (M10) and provider
settlements (M11) reach the ledger. M10 and M11 are not built, so both contracts are verified with synthetic
occurrences only.

Engineering verification is not accountant certification. An accountant reviews the workflow, the accounts used and
the treatment of scheme balances before live use.

## Decisions taken in this phase (16 December 2026)

| Topic | Decision |
| --- | --- |
| Customer documents | **Sales issue them.** An invoice or credit note is created when a sale or return posts. There is no manual entry, so there is one fiscal path. |
| Customer accounts | Credit customers and schemes (insurers, SHA). Type and receivables control account never change. Walk-in cash customers have none. |
| Credit limit | Empty means no limit. Accounting answers a live credit check; it does not refuse a completed sale, because the goods have already left. Sales enforce the answer before the sale. |
| Failed postings | A well-formed sale or settlement is always recorded, even when the ledger refuses it. It waits with the reason and is tried again every minute. |
| Cost of sales | Posts as its own journal from the stock posting queue, in order with every other movement of the product, at the moving average in force. |
| Deposits | A liability until used. Using one against an invoice is a posting. |
| Who prepares and who posts | **Maker-checker** for receipts, deposits and refunds: `accounting.prepare_receivables` and `accounting.post_receivables`. |
| Allocating unused money | Needs only `accounting.prepare_receivables`: no money moves and both sides belong to the same customer. An allocation cannot be undone. |
| Templates | The Accountant role template (version 4) gains both permissions. A new **Receivables clerk** template has `accounting.view` and `accounting.prepare_receivables`. |

Not included:

- opening customer balances (M12 opening data migration);
- bad-debt write-offs and reversing a posted receipt (a wrong receipt is refunded, then entered again);
- matching offline consumption to the sale that explains it (M10 and M16). Offline consumption has already left the
  valuation, so a sale must not repeat that stock quantity until this exists;
- credit reserved for disconnected tills (M10 and M11).

## Sales contract (M10)

`SubmitSaleCommand` is sent in-process. There is no API for it. One `SalePosting` is one completed sale, or one return
when `ReturnOfSaleKey` is set. Amounts are positive for both.

| Part | Content |
| --- | --- |
| Lines | Net amount, tax code, rate and tax; whether it is a medicine; product, base unit and stock quantity when stock moved |
| Tenders | Cash, M-Pesa till or card, after change |
| Charges | A customer account and the amount it owes, with an optional due date. A co-pay is a tender; the scheme's share is a charge |

A line priced with VAT sets `TaxInclusive`, and its tax is checked against the full price. The mark is part of the
occurrence: a replay must carry the same one, and a return should repeat the mark of its sale.

The tenders and charges must equal the lines with their tax. Descriptions must carry no patient details.

| | Debit | Credit |
| --- | --- | --- |
| How it was paid | Cash on hand, M-Pesa till clearing, card clearing; the customer's receivables account | |
| Revenue | | Medicine sales by tax treatment, or non-medicine sales |
| VAT | | VAT output |
| Cost (separate journal) | Cost of goods sold | Inventory |

A return posts the opposite sides. Every line carries the branch.

**Posting once.** The sale key identifies the occurrence. The same content sent again returns the same id and posts
nothing. Different content under a used key is refused.

**Tax** is checked as in [M13.3](accounting-vat-etims.md): the rate in force, the rounding and the product's
classification on the sale date. A return uses the date of its sale.

**Returns** wait until their sale has posted. Together they cannot pass the sale's total, and a credit note cannot pass
what is left of its customer's invoice. The credit note settles its own invoice first; anything beyond what is still
open stays with the customer as credit. Give a returned line a stock quantity only when the goods can be sold again;
they come back at the current average.

**Late sales** keep their date and post into the first open period. Ageing and statements use the document date. The
reconciliation uses the posting date, as the ledger does.

## Settlement contract (M11)

`SubmitSettlementCommand` carries one payout: the provider (M-Pesa till or card), the registered cash account that
received it, and the gross and fee per branch. The net amount must equal gross less fees, so a fee is never mistaken
for missing money (AT-PAY-10).

| Debit | Credit |
| --- | --- |
| The cash account, net | The provider's clearing account, gross by branch |
| Bank and M-Pesa charges, the fee by branch | |

## General posting contract

`SubmitPostingCommand` now refuses the receivables and customer deposits roles and the kinds listed here. Only customer
documents and receipts move those accounts, so each customer balance reconciles to its control account.

## Receipts, deposits and refunds

| Type | Debit | Credit |
| --- | --- | --- |
| Receipt | Money account | The customer's receivables account |
| Deposit | Money account | Customer deposits |
| Deposit used | Customer deposits | The customer's receivables account |
| Refund | The account the receipt or deposit credited | Money account |

- The money account follows the supplier payment rule: once a book has registered cash accounts, only an active one.
- A receipt may settle several invoices, part of one, or none. What is not allocated stays as credit.
- A refund names the receipt or deposit it gives back and never passes what is unused on it.
- Open and unused amounts are checked again when a draft is posted, so two drafts cannot use the same money.
- A discarded draft is kept, and its planned allocations never count.

## Credit check

`GetCustomerCreditQuery` (in-process) returns the limit, the balance, the overdue amount and whether a new amount is
allowed, with the reason when it is not. It counts posted documents only and reserves nothing. This is the ledger side
of SRS-PAY-08; using it at checkout comes with M10.

## Data

- `Customer`, `CustomerDocument` (invoice or credit note), `CustomerReceipt` (receipt, deposit or refund) and
  `CustomerAllocation`.
- `SourcePosting`: one sale, return or settlement as it was sent, with its status, reason and journal.

Customers are deactivated, never deleted. All five are retained facts with no delete endpoint (see `AGENTS.md`,
Persistence Rules).

## API

All routes are under `api/v1/accounting`. Reads need `accounting.view`.

| Method | Route | Permission |
| --- | --- | --- |
| GET | `books/{bookId}/customers` | `accounting.view` |
| POST, PUT | `customers`, `customers/{id}` | `accounting.prepare_receivables` |
| GET | `customers/{id}/statement?from&to` | `accounting.view` |
| GET | `books/{bookId}/customer-documents?customerId&kind&openOnly` | `accounting.view` |
| GET | `books/{bookId}/customer-receipts?customerId&status` | `accounting.view` |
| POST | `customer-receipts`, `customer-receipts/{id}/discard`, `customer-allocations` | `accounting.prepare_receivables` |
| POST | `customer-receipts/{id}/post` | `accounting.post_receivables` |
| GET | `books/{bookId}/aged-receivables?asAt`, `books/{bookId}/receivables-reconciliation?asAt` | `accounting.view` |
| GET | `books/{bookId}/source-postings?status&page` | `accounting.view` |
| POST | `source-postings/process` | `accounting.post_journals` |

## User interface

The accounting page has a **Receivables** area (the `Receivables` component) with five tabs: Customers; Invoices And
Credit Notes (read only); Receipts And Deposits; Receivables Reports; and Sales And Settlements, the queue with the
reason for each refused item and Try Again Now.

## Migrations

- Accounting `AccountingReceivables`: the five tables and their indexes. It also marks the account mapped to the
  customer deposits role as a control account, so manual journals no longer reach it. Check that account for an
  existing manual balance before upgrading: it would show as a difference in the reconciliation.
- IAM `ReceivablesPermissions`: the two permissions and their actions.
- Control plane `ReceivablesCatalogue`: the catalogue entries, the Accountant template version 4 and the Receivables
  clerk template. EF warns about possible data loss on the template's permission array update; the column is rewritten
  with the old keys plus the new ones and nothing is lost.

After deployment, existing roles gain the new permissions in this order:

1. The workspace's Tenant Administrator role is topped up automatically within about five minutes of the API starting
   (`WorkspaceAdministratorAccessWorker`).
2. The administrator then re-applies the Accountant template to the existing Accountant role (Admin Center, Identity &
   Access, Apply Template).

## Verification

- `ReceivablesTests` and `SalesContractValidatorTests` (unit): credit limits, document and receipt rules, the queue's
  final state, and what each contract refuses.
- `AccountingReceivablesTests` (integration): a sale with a co-pay and a scheme share, its replay, its cost at moving
  average and its return; refusal, retry and workspace isolation; a settlement with a fee; and receipts, deposits,
  refunds, ageing, the statement and the reconciliation.
- The demo workspace builds three fictional sales, two customers and a draft receipt, and a reset rebuilds them once.

Test counts and the browser check are in the pull request.
