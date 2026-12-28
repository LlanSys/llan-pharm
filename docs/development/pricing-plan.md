# Pricing plan (M10.1)

Status: **approved by the owner on 26 December 2026, with all six recommendations below; being built**. Approval covers M10.1
only. The later M10 slices each get their own plan.

M10.1 lets a chain set, approve and look up selling prices. It sells nothing: checkout starts with M10.2.

Requirements served: SRS-SAL-01 in part (versioned standard, floor and ceiling prices), the price and tax calculation
behind SRS-SAL-02, and the price side of SRS-FIN-05. Milestone row:
[09 M10](../planning/09-Delivery-and-Decisions.md#remaining-work-checklist).

## M10 slices

| Slice | Outcome | Depends on |
| --- | --- | --- |
| **M10.1 Approved prices** | Versioned prices with independent approval, a price lookup and one shared price and tax calculation | M9, M13.3 |
| M10.2 Connected cash sale | Cart, stock hold, cash and change, receipt, and one sale posted to stock and Accounting | M10.1, DEC 12 |
| M10.3 Price exceptions | Named approval tied to one line, amount, reason and expiry (SRS-SAL-03) | M10.2 |
| M10.4 Offline cash sale | Signed prices on the till; a sale that survives a restart and a lost reply | M10.2, M10.3 |
| M8.4b Prescription handover | Release, label and batch evidence linked to the sale | M10.2 |

Until M10.3, a sale outside the approved price range is refused.

## Decisions (approved 26 December 2026)

| # | Question | Decision | Why |
| --- | --- | --- | --- |
| 1 | Do entered prices include VAT? | **Yes** | The approved price is then the price the customer pays. |
| 2 | How is VAT taken out of that price? | **VAT = price x rate / (100 + rate), rounded; net = price - VAT** | The current ledger rule cannot post some prices. See below. The tax owner must confirm it before live use. |
| 3 | Where does a price apply? | **One price per legal owner, with optional branch prices** | Most branches share prices. A branch price replaces the owner price for that branch only. |
| 4 | What is priced? | **Each pack version, in KES** | A strip and a box can differ. If a pack's unit count changes, its old price no longer applies. |
| 5 | Who approves? | **A different person from the one who proposed it**, using new `pricing.manage` and `pricing.approve` permissions | Matches catalog and accounting approvals without giving catalog approvers control of prices. |
| 6 | Can a price be below cost? | **Allowed only with a stated reason, and the approver sees a warning** | Supports clearing short-dated stock while leaving a record. |

### Why decision 2 is needed

The ledger accepts a line only when VAT equals the rounded net amount times the rate. For some VAT-inclusive prices, no
net amount in whole cents satisfies that.

At KES 70.00 and 16%:

| Net | VAT the ledger expects | Total |
| --- | --- | --- |
| 60.34 | 9.65 | 69.99 |
| 60.35 | 9.66 | 70.01 |

A check of every price from KES 0.01 to 10,000.00 found 13.8% affected, including KES 65, 70, 75 and 80. The approved
rule gives VAT 9.66 and net 60.34, which total exactly 70.00.

The posting contract therefore needs to know whether a line was priced with or without VAT, and check it by the matching
rule. Existing postings keep the current rule. The basis is stored with the tax snapshot, so replays and reversals use
the same rule.

## What will be built

### Price records

Pricing goes in a new `Operations/Pricing` feature. Operations already owns products, packs, branches and stock, so a later
sale can check its price and move its stock in one transaction.

- **Price version:** legal owner, optional branch, pack version, standard price, floor, ceiling and start time.
- Prices are above zero, have at most two decimals, and satisfy floor <= standard <= ceiling.
- An approved version is never edited. A new price is a new version with a later start.
- A version can be withdrawn by proposal and approval. History remains.
- A price cannot start in the past.

### Lookup

For a branch, pack and time, the lookup uses:

1. the branch price in force;
2. otherwise the legal owner's price in force;
3. otherwise no price, and the pack cannot be sold.

It returns the price version id with the amounts, so a sale can keep what it used. Retired products and ended packs have no
current price. A product with no tax classification is reported as **not ready to sell**; no tax is guessed.

### Calculation

One calculation returns the standard price, sold price, discount, net, VAT, rate and rounding for a line. It works on the
line total, not on each unit, so rounding happens once.

Accounting remains the owner of tax codes and rates. Pricing reads them through a small Accounting-owned contract, as it
does the average cost for the below-cost warning. If there is no cost yet, the screen says so.

### Screen

A **Prices** page for the connected workspace:

- list by legal owner and branch, with filters for unpriced packs and prices awaiting approval;
- propose, approve, reject and withdraw, with history;
- net, VAT and margin shown before approval;
- clear notices for a missing tax classification or cost.

## Not included

- carts, receipts, payments or any stock movement;
- prices on the offline till;
- promotions, customer or insurance price lists, and bulk import;
- cash rounding, which belongs with M10.2;
- currencies other than KES.

## Build order

1. Tax basis in the Accounting posting contract, with its migration and regression tests. Built and locally
   verified on 26 December 2026.
2. Price records, rules, permissions and the Operations migration.
3. Proposal, review, withdrawal and lookup APIs.
4. Prices page.
5. Full verification, development record and requirement coverage.

Step 1 is a separate pull request because it changes the ledger. Steps 2 to 5 form the second.

## Acceptance checks

- The proposer cannot approve their own price.
- When two proposals compete for the same start, only one can be approved. Retrying a request changes nothing.
- A new price leaves earlier versions unchanged, and a lookup for an earlier time returns the earlier price.
- A branch price affects only its branch. Another tenant cannot read or use it.
- A revised pack has no price until one is approved.
- Every KES price from 0.01 to 10,000.00 splits into net and VAT that add back exactly at 16%, with both rounding rules.
- A line priced with VAT posts to the ledger, repeats safely and reverses exactly. Existing net-priced postings still pass.
- An unclassified product is refused.
- Upgrade is tested on a database with existing accounting data.
- The page is checked in the browser at desktop and narrow widths.

## Needed before live use

- Tax owner: confirm the VAT method, rounding and KRA tax types.
- Accountant: confirm the below-cost rule.
- Chain owner: supply and approve actual prices.

Development and tests use synthetic prices.
