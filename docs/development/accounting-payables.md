# Accounting payables (M13.4)

Phase 4 of the [accounting plan](accounting-plan.md). It covers supplier accounts, expense invoices and credit notes,
supplier payments with allocations, and the payables reports: aged payables, the supplier statement and the
reconciliation to the trade payables control account. Stock invoice lines, goods received not invoiced (GRNI) and
three-way matching come with M12 purchasing, which uses this phase's supplier, document and posting model.

Engineering verification is not accountant certification. An accountant reviews the workflow, the control account
setup and the reports before live use.

## Decisions taken in this phase (14 December 2026)

| Topic | Decision |
| --- | --- |
| Who prepares and who posts | **Maker-checker** for invoices, credit notes and payments. `accounting.prepare_payables` prepares and discards drafts and allocates credit; `accounting.post_payables` posts. The person who prepared a draft cannot post it. Journal rights do not post payables. |
| Control account | A supplier's payables account is chosen when the supplier is created (default: the `trade-payables` role, 2100) and never changes. It must be an active liability **control** account that accepts postings, so manual journals cannot touch it. |
| Input VAT | Recoverable input VAT needs the supplier's **eTIMS invoice number** on the document. Input VAT on a code that is not recoverable is added to the line's cost instead. |
| Corrections | A posted invoice is never altered (AT-PUR-06). A **credit note** linked to the original reverses part or all of it, never more than the original less earlier credit notes (drafts included). |
| Settling invoices | Payments and posted credit notes are **allocated** to invoices. An allocation is a separate row, never edited, and counts only once its source is posted. Money not allocated stays on the supplier as an advance or unused credit. |
| Templates | The Accountant role template (version 2) gains both payables permissions. A new **Payables clerk** template has `accounting.view` and `accounting.prepare_payables`. Existing roles made from the Accountant template get the new permissions only when the template is re-applied. |

Also decided while building:
- `SupplierInvoice`, `SupplierCreditNote` and `SupplierPayment` are ledger-owned source kinds. The posting contract
  refuses them, as it refuses `Manual`, `VatSettlement` and the others.
- Supplier codes are stored upper-case and are unique per set of books. A KRA PIN, when given, must be a letter, nine
  digits and a letter (for example `P051234567X`).
- The supplier reference (their invoice or credit note number) is unique per supplier and kind among documents that
  are not discarded, so the same invoice cannot be entered twice.
- Payment terms are 0 to 365 days. An invoice with no due date is due after the supplier's terms.

## Data

- **Supplier** (`Supplier`): code, name, KRA PIN, payment terms, default expense account, payables account, active
  flag. A supplier is deactivated, never deleted; an inactive supplier takes no new documents or payments.
- **Supplier document** (`SupplierDocument`, kind Invoice or CreditNote) with lines (`SupplierDocumentLine`):
  - supplier reference, eTIMS invoice number, document date, due date and narration;
  - a credit note points at its original invoice, and only a credit note does;
  - each line has an account, an optional branch (required where the account requires one), a description and a
    tax snapshot (code, direction Input, rate, rounding, net amount, tax amount, recoverable);
  - totals are kept on the document: net, tax, recoverable tax and total.
- **Supplier payment** (`SupplierPayment`): the asset account paid from (bank, cash or M-Pesa), optional branch,
  date, reference and amount.
- **Supplier allocation** (`SupplierAllocation`): invoice, source (a payment or a credit note), amount and effective
  date.

Every entity is a retained fact with no delete endpoint (see `AGENTS.md`, Persistence Rules). Drafts are discarded,
not deleted, and stay for the audit trail. Database check constraints repeat the main rules: positive amounts,
maker-checker on posting, posted documents carry a journal, a credit note has an original, and the due date is not
before the document date.

## Workflow

1. **Set up suppliers.** Add the supplier with its terms and, optionally, a default expense account.
2. **Enter an invoice.** Lines go to expense (or other non-control) accounts with a tax code. The server prices each
   line from the rate in force on the invoice date and stores the snapshot. The draft is checked again when posted:
   if a rate or account changed in between, posting is refused and the draft must be re-entered.
3. **Post it** (another person, after a confirmation):

   | Account | Debit | Credit |
   | --- | ---: | ---: |
   | Each line's account (net plus any non-recoverable tax) | cost | |
   | VAT input (1410) | recoverable tax | |
   | Supplier's payables account (2100) | | total |

4. **Credit note**, if needed, from the posted invoice. Posting reverses the entries above for the credited amount and
   allocates the credit to the original invoice, up to what is still open on it.
5. **Prepare a payment.** Choose the supplier and the account paid from, and allocate the amount to open invoices
   (or "Allocate oldest first"). Anything left over is an advance. Planned allocations are checked again when the
   payment is posted. Each allocation takes effect on the later of the payment date and the invoice date.

   | Account | Debit | Credit |
   | --- | ---: | ---: |
   | Supplier's payables account | amount | |
   | Account paid from | | amount |

6. **Allocate unused credit** later: an advance or a credit note's remaining amount can be set against an invoice
   posted afterwards, dated on or after both documents.

All postings use the ledger's period rules: the date must fall in an open period of the set of books.

## Reports

- **Aged payables** as at a date: each supplier's open invoices by days past due (not yet due, 1-30, 31-60, 61-90,
  over 90), unused credit, and the balance. Documents and allocations count only from their own dates, so an earlier
  date shows the position as it was then.
- **Supplier statement** for a date range: opening balance, then every posted invoice, credit note and payment with a
  running balance, and the closing balance. The closing balance equals the supplier's balance on the list.
- **Payables reconciliation** as at a date: for each payables control account, the sum of supplier balances against
  the ledger balance (credits less debits posted up to the date), and the difference. A difference other than zero
  means something was posted to the control account outside payables and needs investigating.

## API

All routes are under `api/v1/accounting`. Reads need `accounting.view`; writes need `accounting.prepare_payables`,
except the two post routes, which need `accounting.post_payables`.

| Method | Route | Purpose |
| --- | --- | --- |
| GET | `books/{bookId}/suppliers` | Suppliers with balances |
| POST, PUT | `suppliers`, `suppliers/{id}` | Add or update a supplier |
| GET | `suppliers/{id}/statement?from&to` | Supplier statement |
| GET | `books/{bookId}/supplier-documents?supplierId&kind&status` | Invoices and credit notes |
| GET | `supplier-documents/{id}` | One document with lines and allocations |
| POST | `supplier-invoices`, `supplier-credit-notes` | Prepare a draft |
| POST | `supplier-documents/{id}/post`, `supplier-documents/{id}/discard` | Post or discard a draft |
| GET | `books/{bookId}/supplier-payments?supplierId` | Payments with allocations |
| POST | `supplier-payments`, `supplier-payments/{id}/post`, `supplier-payments/{id}/discard` | Prepare, post or discard |
| POST | `supplier-allocations` | Allocate unused credit to an invoice |
| GET | `books/{bookId}/aged-payables?asAt`, `books/{bookId}/payables-reconciliation?asAt` | Reports |

## User interface

The accounting page has a **Payables** area with four tabs: Suppliers, Invoices And Credit Notes, Payments, and
Payables Reports (aged payables, the reconciliation and the supplier statement). Post buttons show only to someone
with `accounting.post_payables` who did not prepare the draft, and posting asks for confirmation first.

"Pay From" lists every asset account that takes postings, because the chart does not yet mark which ones are cash or
bank. Registered cash accounts in M13.5 will narrow it.

## Migrations

- Accounting `AccountingPayables`: the five payables tables and their indexes. Journal tables are unchanged.
- IAM `AccountingPayablesPermissions`: the two permissions and their actions.
- Control plane `AccountingPayablesCatalogue`: the catalogue entries, the Accountant template version 2 and the
  Payables clerk template. EF warns about possible data loss on the template's permission array update; the column is
  rewritten with the old keys plus the new ones and nothing is lost.

After deployment, existing roles gain the new permissions in this order:

1. The workspace's Tenant Administrator role is topped up automatically within about five minutes of the API starting
   (`WorkspaceAdministratorAccessWorker`).
2. The administrator then re-applies the Accountant template to the existing Accountant role (Admin Center, Identity &
   Access, Apply Template). Before step 1 this is refused, because an administrator cannot grant a permission they do
   not hold.

On a local stack, `scripts/refresh-local-stack.ps1` migrates only the ControlPlane, IAM and Shared contexts. Apply this
context's migration as well:

```powershell
dotnet ef database update -c AccountingPostgreSqlDBContext --project src/Backend/Persistence/LP.Persistence --startup-project src/Backend/Api/LP.Api
```

## Verification

- Unit: `PayablesTests` (KRA PIN format, ageing buckets, document totals with non-recoverable tax, input-only tax
  lines, maker-checker and the end of editing after posting or discarding, credit note links, positive allocations,
  supplier normalisation).
- Integration: `AccountingPayablesTests`:
  - suppliers: permissions, KRA PIN format, control account choice, unique codes;
  - invoices: eTIMS number for recoverable VAT, control accounts and missing branches refused, duplicate references
    refused, due date from terms, maker-checker, journal rights cannot post, the posted journal and its tax snapshot;
  - credit notes: limit and date checks, the reversing journal and the automatic allocation; the invoice is unchanged;
  - non-recoverable VAT added to the cost; forged supplier source kinds refused by the posting contract; another
    workspace cannot read or change the documents;
  - payments: account checks, over-allocation refused, discarded drafts settle nothing, maker-checker, the journal,
    effective dates, later allocation of unused credit, advances;
  - aged payables at three dates, the statement's running balance, and a reconciliation difference of zero.
- Browser check on the local stack (15 December 2026, two users, fictional data): a supplier, an invoice of 11,600, a
  credit note of 1,160 and a payment of 5,000, each posted by the other person. Aged payables, the supplier balance and
  the ledger all showed 5,440.
