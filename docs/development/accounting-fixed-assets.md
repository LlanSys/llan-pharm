# Accounting fixed assets (M13.8)

Phase 8, the last phase of the [accounting plan](accounting-plan.md). It covers asset categories, the asset register,
monthly straight-line depreciation, disposal with a gain or loss, and the agreement of the register with the ledger.

Engineering verification is not accountant certification. An accountant reviews the useful lives, the month convention
and the disposal entry before live use. The depreciation here is for the accounts. Tax wear and tear allowances follow
other rates and are not calculated.

## Decisions taken in this phase (17 December 2026)

| Topic | Decision |
| --- | --- |
| How the cost reaches the ledger | Through the supplier bill, cash payment or opening balance that paid for the asset. Registering an asset posts nothing, so a purchase is never counted twice. |
| Who puts an asset on the register | One person prepares it and another approves it. An approved asset's figures do not change. |
| Month convention | The month an asset is ready for use is charged in full. The month it leaves is not charged. |
| When depreciation posts | By itself, after the month ends. Nobody has to approve it: it follows from figures a second person already approved. |
| A late registration | Missed months that are still open are charged in their own month. Closed months are caught up in the first open one. |
| Gain or loss | One account, 4910 Gain or loss on asset disposal, takes the sale price and the carrying amount. Its balance is the gain or loss, and the VAT line rests on the price. |
| A wrong registration | A **correction** takes the asset off the register and takes back its depreciation. The cost stays in the ledger, so the asset can be registered again with the right figures. |

## Register

`AssetCategory` names the account that holds the cost and suggests a useful life. The account must be an ordinary asset
account: not a heading, a control account, a registered cash account or accumulated depreciation. It is fixed once the
category exists. **Add Pharmacy Categories** adds one for each of 1510, 1520 and 1530 with editable lives of 96, 84 and 36
months.

`FixedAsset` holds the code, category, branch, serial number, reference, the dates acquired and ready for use, cost,
residual value and life in months. An asset with a residual value equal to its cost, such as land, never depreciates.

An asset in use before the books start needs its depreciation from earlier records and the month end it reaches. The rest
of the cost is then spread over the rest of its life. Without it the asset is refused, because the first run would charge
earlier years to this one.

A code is unique among drafts, assets in use and disposed assets. Discarding or correcting an asset frees its code.

## Depreciation

The total charged to the end of month *n* of a life of *N* months is `(cost - residual value) * n / N`, rounded half up to
two decimals. A month's charge is that total less what is already charged, so roundings never add up to an error and the
last month lands exactly on the residual value.

`PostDepreciationAsync` charges every month that has ended, has an open period, and has an asset behind its schedule. Each
month is one journal dated its last day, through the posting contract by role, with one pair of lines per branch. The
source key is the month and a run number, such as `2026-03/1`. `DepreciationCharge` keeps what each asset was charged.
Running again posts nothing. The work runs under the lock of the set of books.

`StockPostingWorker` sends `ProcessDepreciationCommand` every minute with the other posting queues. It charges a set of
books at most once a day, so assets approved during a day are caught up together the next day. **Run Depreciation** does it
at once.

An asset at an inactive branch cannot post. It is left out, named on the Depreciation tab, and still counts as due in the
close checklist.

## Disposal

`AssetDisposal` is a sale, a write-off or a correction. One person prepares it and another posts it. The figures of a draft
are a preview: they are worked out again when it posts.

Posting a sale or write-off makes one journal:

1. Depreciation up to the month before, or taken back for the month it left if that month had already run.
2. Accumulated depreciation and the cost come off the books.
3. The carrying amount is debited to 4910. For a sale, the price before VAT is credited to it, output VAT is posted if a
   tax code was chosen, and the whole amount received goes into the chosen cash account.

The date cannot be in the future, in a closed period, or before the last month the asset was charged for. A disposal found
out later is dated in that last month or after. The VAT of a sale appears in the VAT summary like any other output tax.

## Agreement with the ledger

`GetAssetReconciliationQuery` compares cost and accumulated depreciation with the ledger for each account and branch on any
date. A cost in the ledger with no approved asset, or an asset whose bill is not posted, shows as a difference.

The [close checklist](accounting-period-close.md) has two new checks, both of which can be overridden with a reason: no
depreciation is due for the period, and the register agrees with the ledger at its end. Until the first asset is approved
the second is advice only. Drafts of assets and disposals join the drafts check and the report cutoff.

## API

All routes are under `api/v1/accounting`.

| Method | Route | Permission |
| --- | --- | --- |
| GET | `books/{bookId}/asset-categories`, `fixed-assets?status`, `depreciation`, `asset-disposals?status`, `asset-reconciliation?asAt` | `accounting.view` |
| GET | `fixed-assets/{id}/charges` | `accounting.view` |
| POST | `books/{bookId}/asset-categories/template`, `asset-categories` | `accounting.prepare_assets` |
| PUT | `asset-categories/{id}` | `accounting.prepare_assets` |
| POST | `fixed-assets`, `fixed-assets/{id}/discard`, `asset-disposals`, `asset-disposals/{id}/discard` | `accounting.prepare_assets` |
| POST | `fixed-assets/{id}/approve`, `asset-disposals/{id}/post`, `books/{bookId}/depreciation/run` | `accounting.post_assets` |

The Accountant role template (version 5) has both permissions; applying it again gives them to existing Accountant roles.
The Tenant Administrator role is topped up automatically.

## Existing sets of books

Books opened before this phase lack the roles `depreciation`, `accumulated-depreciation` and `asset-disposal`, and account
4910. **Map Missing Roles From The Pharmacy Chart** on the Chart Of Accounts tab adds them. Registering an asset says so
until that is done.

## User interface

The accounting page has a **Fixed Assets** area (the `FixedAssets` component) with five tabs: Register, Depreciation,
Disposals, Categories and Agreement With Ledger. The register downloads as CSV.

## Not included

- Revaluation, impairment and other depreciation methods, as the plan says.
- Moving an asset to another branch, and splitting or partly disposing of one.
- Changing the life or residual value of an approved asset. A correction and a new registration does it, but restates the
  depreciation instead of spreading the change over the months to come.
- A yearly schedule of additions, disposals and charges by category.
- Tax wear and tear allowances.

## Verification

- `FixedAssetTests` (unit): rounding, catch-up, depreciation brought forward, the disposal month, impossible figures,
  maker-checker and the disposal rules.
- `AccountingFixedAssetTests` (integration): one charge per ended month, a late asset across a closed month, the daily job,
  a sale with VAT and a gain, a write-off that catches up depreciation, a correction and a new registration, the close
  checks, agreement with the ledger on several dates, permissions and workspace isolation.
