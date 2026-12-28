using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Receivables;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Tests.Integration.TestFixtures;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace LP.Tests.Integration.Features.Accounting;

/// <summary>
/// The sales and settlement contracts with synthetic occurrences, and the customer accounts, receipts, deposits and reports that
/// follow from them.
/// </summary>
[Collection("Starter API")]
public sealed class AccountingReceivablesTests(LlanPharmWebApplicationFactory factory)
{
    private const string Root = "/api/v1/accounting/";
    private const string Stock = "/api/v1/operations/stock/";
    private const string StockPermissions = "branches.view,branches.manage,catalog.view,catalog.manage,catalog.approve,stock.view,stock.manage,stock.approve";
    private const string Accountant = "accounting.view,accounting.configure,accounting.prepare_receivables,accounting.post_receivables,accounting.post_journals";
    private static readonly int Year = TimeProvider.System.GetUtcNow().Year;

    private static DateOnly Today => DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime);

    [Fact]
    public async Task ASaleAndItsReturnPostOnceWithRevenueVatCustomerShareAndStockCost()
    {
        using var data = await Prepare();
        var scheme = await Post(data.Preparer, "customers", Customer(data, "SCHEME", "Scheme", null));
        var document = await StockPost(data.Stock, "documents", new CreateStockDocumentRequest(Guid.CreateVersion7(), data.LocationA, "Opening", "OPEN-A",
            "Synthetic reviewed source", [new(data.BatchA, 100, null, 10m)]));

        await StockPost(data.StockReviewer, $"documents/{document}/post", new ApprovalRequest("Checked"));
        await Post(data.Approver, "stock-postings/process", null, typed: false);

        // A patient pays a co-pay three ways and the scheme owes the rest: one VAT-rated shelf item and one exempt medicine.
        var sale = new SalePosting(data.OwnerId, data.BranchA, "SALE-1", "RCT-0001", Today, TimeProvider.System.GetUtcNow(),
            [
                new SaleLine("Synthetic stock", false, 1_000m, data.Vat16, 16m, 160m, data.ProductA, 20, "each"),
                new SaleLine("Synthetic medicine", true, 500m, data.Exempt, 0m, 0m)
            ],
            [new SaleTender(SaleTenderMethod.Cash, 300m), new SaleTender(SaleTenderMethod.MpesaTill, 200m), new SaleTender(SaleTenderMethod.Card, 60m)],
            [new SaleCharge(scheme, 1_100m)]);

        var first = await Submit(data, sale);
        Assert.True(first.IsSuccess, first.Message);

        // AT-FIN-01: the same occurrence posts nothing new however its amounts are written; changed content is refused.
        var replay = await Submit(data, sale with
        {
            Tenders = [sale.Tenders[0] with { Amount = 300.00m }, sale.Tenders[1], sale.Tenders[2]]
        });

        Assert.Equal(first.Data, replay.Data);
        Assert.False((await Submit(data, sale with
        {
            Reference = "RCT-0002"
        })).IsSuccess);

        var posted = Assert.Single(await Queue(data, "Posted"));
        Assert.Equal(("Sale", "RCT-0001", 1_660m), (posted.Kind, posted.Reference, posted.Total));
        var journal = await Get<JournalResponse>(data.Approver, $"journals/{posted.JournalId}");
        Assert.Equal([("1110", 300m, 0m), ("1150", 200m, 0m), ("1160", 60m, 0m), ("4200", 0m, 1_000m), ("4120", 0m, 500m), ("2200", 0m, 160m), ("1220", 1_100m, 0m)],
            journal.Lines.Select(line => (line.AccountCode, line.Debit, line.Credit)));

        Assert.All(journal.Lines, line => Assert.Equal(data.BranchA, line.BranchId));

        // The stock cost follows through the stock queue at moving average, once.
        await Post(data.Approver, "stock-postings/process", null, typed: false);
        await Post(data.Approver, "stock-postings/process", null, typed: false);
        var cost = Assert.Single((await Get<LedgerPage<StockPostingResponse>>(data.Approver, $"books/{data.BookId}/stock-postings?status=Posted")).Items,
            item => item.SourceKind == "SaleCost");

        Assert.Equal(200m, cost.Value);
        Assert.Equal([("1310", 0m, 200m), ("5100", 200m, 0m)], (await Sides(data, cost.JournalId)).Order());

        // A return reverses the sides, credits the invoice and puts sellable stock back.
        var returned = sale with
        {
            SaleKey = "RETURN-1",
            Reference = "CRN-0001",
            ReturnOfSaleKey = "SALE-1",
            RecordedAt = TimeProvider.System.GetUtcNow(),
            Lines = [new SaleLine("Synthetic stock", false, 100m, data.Vat16, 16m, 16m, data.ProductA, 2, "each")],
            Tenders = [],
            Charges = [new SaleCharge(scheme, 116m)]
        };

        Assert.True((await Submit(data, returned)).IsSuccess);
        Assert.True((await Submit(data, returned)).IsSuccess);
        var documents = await Documents(data, scheme);
        Assert.Equal([("CreditNote", 116m, 116m, 0m), ("Invoice", 1_100m, 116m, 984m)],
            documents.OrderBy(item => item.Kind, StringComparer.Ordinal).Select(item => (item.Kind, item.Total, item.Allocated, item.Open)));

        var credit = documents.Single(item => item.Kind == "CreditNote");
        Assert.Equal("RCT-0001", credit.OriginalReference);
        Assert.Equal([("4200", 100m, 0m), ("2200", 16m, 0m), ("1220", 0m, 116m)], await Sides(data, credit.JournalId));

        await Post(data.Approver, "stock-postings/process", null, typed: false);
        var valuation = await Get<StockValuationResponse>(data.Approver, $"books/{data.BookId}/stock-valuation");
        Assert.Equal((820m, 0m, 82L), (valuation.SubledgerValue, valuation.Difference, Assert.Single(valuation.Rows).Quantity));

        // More than was sold, or more than the customer was charged, is held with its reason.
        Assert.True((await Submit(data, returned with
        {
            SaleKey = "RETURN-2",
            Lines = [new SaleLine("Synthetic medicine", true, 5_000m, data.Exempt, 0m, 0m)],
            Charges = [new SaleCharge(scheme, 5_000m)]
        })).IsSuccess);

        Assert.True((await Submit(data, returned with
        {
            SaleKey = "RETURN-3",
            Lines = [new SaleLine("Synthetic medicine", true, 1_000m, data.Exempt, 0m, 0m)],
            Charges = [new SaleCharge(scheme, 1_000m)]
        })).IsSuccess);

        var held = await Queue(data, "Failed");
        Assert.Contains("1544.00 left to return", held.Single(item => item.Total == 5_000m).StatusReason, StringComparison.Ordinal);
        Assert.Contains("984.00 left to credit", held.Single(item => item.Total == 1_000m).StatusReason, StringComparison.Ordinal);
        Assert.Equal(2, (await Documents(data, scheme)).Count);

        var reconciliation = await Reconciliation(data);
        Assert.Equal(984m, reconciliation.Rows.Single(row => row.Account.StartsWith("1220", StringComparison.Ordinal)).SubledgerBalance);
        Assert.All(reconciliation.Rows, row => Assert.Equal(0m, row.Difference));
    }

    [Fact]
    public async Task ATaxInclusivePricePostsExactlyRepeatsSafelyAndReturns()
    {
        using var data = await Prepare();
        var customer = await Post(data.Preparer, "customers", Customer(data, "SHELF", "Credit", null));

        // No net amount plus 16% makes 70.00, so the tax has to come out of the price.
        var line = new SaleLine("Synthetic stock", false, 60.34m, data.Vat16, 16m, 9.66m, data.ProductA, TaxInclusive: true);
        var sale = new SalePosting(data.OwnerId, data.BranchA, "SHELF-1", "RCT-0070", Today, TimeProvider.System.GetUtcNow(), [line], [],
            [new SaleCharge(customer, 70m)]);

        var first = await Submit(data, sale);
        Assert.True(first.IsSuccess, first.Message);
        Assert.Equal(first.Data, (await Submit(data, sale)).Data);
        var posted = Assert.Single(await Queue(data, "Posted"));
        var journal = await Get<JournalResponse>(data.Approver, $"journals/{posted.JournalId}");
        Assert.Equal([("4200", 0m, 60.34m), ("2200", 0m, 9.66m), ("1210", 70m, 0m)],
            journal.Lines.Select(item => (item.AccountCode, item.Debit, item.Credit)));

        Assert.True(Assert.Single(journal.Lines, item => item.TaxAmount is not null).TaxInclusive);

        // The basis is part of the occurrence.
        Assert.False((await Submit(data, sale with { Lines = [line with { TaxInclusive = false }] })).IsSuccess);

        // The same amounts without the basis fail the net rule and wait with the reason.
        Assert.True((await Submit(data, sale with { SaleKey = "SHELF-2", Lines = [line with { TaxInclusive = false }] })).IsSuccess);
        Assert.Contains("is not its taxable amount", Assert.Single(await Queue(data, "Failed")).StatusReason, StringComparison.Ordinal);

        Assert.True((await Submit(data, sale with { SaleKey = "SHELF-R", Reference = "CRN-0070", ReturnOfSaleKey = "SHELF-1" })).IsSuccess);
        var credit = Assert.Single(await Documents(data, customer), item => item.Kind == "CreditNote");
        Assert.Equal([60.34m, 9.66m], (await Sides(data, credit.JournalId)).Where(item => item.Item2 > 0).Select(item => item.Item2));
        Assert.Equal(0m, Assert.Single(await Documents(data, customer), item => item.Kind == "Invoice").Open);
    }

    [Fact]
    public async Task ARefusedOccurrenceWaitsWithItsReasonAndPostsOnceTheCauseIsFixed()
    {
        using var data = await Prepare();
        var customer = await Post(data.Preparer, "customers", Customer(data, "CLINIC", "Credit", null));

        // A return that arrives before its sale waits for it.
        var sale = CreditSale(data, "LATE-1", Date(3, 1), customer, 1_000m, 160m);
        var early = sale with
        {
            SaleKey = "LATE-R",
            Reference = "LATE-R",
            ReturnOfSaleKey = "LATE-1"
        };

        Assert.True((await Submit(data, early)).IsSuccess);
        Assert.Contains("not in the ledger yet", Assert.Single(await Queue(data, "Failed")).StatusReason, StringComparison.Ordinal);
        Assert.True((await Submit(data, sale)).IsSuccess);

        using var viewer = Client(data.Tenant, "viewer", "accounting.view");
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync(Root + "source-postings/process", null)).StatusCode);
        Assert.Equal(new SourcePostingRunResponse(1, 0), await Retry(data.Approver));
        Assert.Equal(new SourcePostingRunResponse(0, 0), await Retry(data.Approver));
        Assert.Equal(0m, (await Get<IReadOnlyList<CustomerResponse>>(data.Approver, $"books/{data.BookId}/customers")).Single().Balance);

        // An owner without books keeps its sale too, and a wrong tax is held rather than posted.
        Assert.True((await Submit(data, sale with
        {
            SaleKey = "NO-BOOK",
            LegalOwnerId = Guid.CreateVersion7()
        })).IsSuccess);

        Assert.True((await Submit(data, CreditSale(data, "BAD-TAX", Date(3, 2), customer, 1_000m, 150m))).IsSuccess);
        Assert.Equal(new SourcePostingRunResponse(0, 2), await Retry(data.Approver));
        Assert.Contains("VAT16", Assert.Single(await Queue(data, "Open")).StatusReason, StringComparison.Ordinal);

        // Another workspace neither sees nor works this queue.
        var otherTenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(otherTenant, "Accounting");
        using var outsider = Client(otherTenant, "outsider", Accountant);
        Assert.False((await outsider.GetAsync(Root + $"books/{data.BookId}/source-postings")).IsSuccessStatusCode);
        Assert.False((await outsider.GetAsync(Root + $"books/{data.BookId}/customers")).IsSuccessStatusCode);
        Assert.False((await outsider.GetAsync(Root + $"customers/{customer}/statement?from={Date(1, 1):yyyy-MM-dd}&to={Date(12, 31):yyyy-MM-dd}")).IsSuccessStatusCode);
        Assert.Equal(new SourcePostingRunResponse(0, 0), await Retry(outsider));
    }

    [Fact]
    public async Task AProviderSettlementClearsItsAccountAndShowsTheFeeApart()
    {
        using var data = await Prepare();
        var bank = await Post(data.Approver, "cash-accounts", new CreateCashAccountRequest(data.BookId, data.Accounts["1130"], null, "Bank", "Synthetic bank", null, null));
        Assert.True((await Submit(data, CreditSale(data, "TILL-1", Date(3, 1), Guid.Empty, 1_000m, 160m) with
        {
            Tenders = [new SaleTender(SaleTenderMethod.MpesaTill, 1_160m)],
            Charges = []
        })).IsSuccess);

        var settlement = new SettlementPosting(data.OwnerId, "SET-1", "MPESA-SET-1", SettlementProvider.MpesaTill, bank, Date(3, 2),
            TimeProvider.System.GetUtcNow(), 1_140m, [new SettlementLine(data.BranchA, 1_160m, 20m)]);

        var first = await Send(data, new SubmitSettlementCommand(settlement));
        Assert.True(first.IsSuccess, first.Message);
        Assert.Equal(first.Data, (await Send(data, new SubmitSettlementCommand(settlement))).Data);
        Assert.False((await Send(data, new SubmitSettlementCommand(settlement with
        {
            NetAmount = 1_150m,
            Lines = [new SettlementLine(data.BranchA, 1_160m, 10m)]
        }))).IsSuccess);

        var posted = Assert.Single(await Queue(data, "Posted"), item => item.Kind == "ProviderSettlement");
        Assert.Equal([("6130", 20m, 0m), ("1150", 0m, 1_160m), ("1130", 1_140m, 0m)], await Sides(data, posted.JournalId));
        var trial = await Get<TrialBalanceResponse>(data.Approver, $"books/{data.BookId}/trial-balance?from={Date(1, 1):yyyy-MM-dd}&to={Date(12, 31):yyyy-MM-dd}");
        Assert.DoesNotContain(trial.Rows, row => row.Code == "1150" && (row.ClosingDebit != 0 || row.ClosingCredit != 0));

        // An account that is not registered is held, not guessed.
        Assert.True((await Send(data, new SubmitSettlementCommand(settlement with
        {
            SettlementKey = "SET-2",
            CashAccountId = Guid.CreateVersion7()
        }))).IsSuccess);

        Assert.Contains("registered cash account", Assert.Single(await Queue(data, "Failed")).StatusReason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReceiptsDepositsAndRefundsNeedASecondPersonAndTheReportsFollowThem()
    {
        using var data = await Prepare();
        using var viewer = Client(data.Tenant, "viewer", "accounting.view");
        using var journalsOnly = Client(data.Tenant, "journals-only", "accounting.view,accounting.prepare_journals,accounting.post_journals");

        // Customer accounts: unique codes and a receivables control account.
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root + "customers", Customer(data, "CLINIC", "Credit", 20_000m))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await journalsOnly.PostAsJsonAsync(Root + "customers", Customer(data, "CLINIC", "Credit", 20_000m))).StatusCode);
        await Refused(data.Preparer, "customers", Customer(data, "CLINIC", "Credit", 20_000m) with
        {
            ReceivablesAccountId = data.Accounts["1130"]
        });

        var customer = await Post(data.Preparer, "customers", Customer(data, "clinic", "Credit", 20_000m));
        await Refused(data.Preparer, "customers", Customer(data, "CLINIC", "Credit", null));

        Assert.True((await Submit(data, CreditSale(data, "I-1", Date(1, 10), customer, 10_000m, 1_600m))).IsSuccess);
        Assert.True((await Submit(data, CreditSale(data, "I-2", Date(3, 1), customer, 5_000m, 800m))).IsSuccess);
        var documents = await Documents(data, customer);
        var first = documents.Single(item => item.Reference == "I-1").Id;
        var second = documents.Single(item => item.Reference == "I-2");
        Assert.Equal((Date(3, 31), 5_800m), (second.DueDate, second.Open));

        // A receipt enters a bank, cash or M-Pesa account and allocates no more than is open.
        var receipt = new CreateCustomerReceiptRequest(data.BookId, customer, "Receipt", data.Accounts["1130"], null, Date(2, 15), "EFT-1", 15_000m,
            [new ReceiptAllocationRequest(first, 11_600m), new ReceiptAllocationRequest(second.Id, 3_000m)]);

        await Refused(data.Preparer, "customer-receipts", receipt with
        {
            MoneyAccountId = data.Accounts["1210"]
        });

        await Refused(data.Preparer, "customer-receipts", receipt with
        {
            MoneyAccountId = data.Accounts["1110"]
        });

        await Refused(data.Preparer, "customer-receipts", receipt with
        {
            Allocations = [new ReceiptAllocationRequest(second.Id, 6_000m)]
        });

        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "customer-receipts", receipt with
        {
            Amount = 14_000m
        })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "customer-receipts", receipt with
        {
            Kind = "Deposit"
        })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await data.Preparer.PostAsJsonAsync(Root + "customer-receipts",
            receipt with
            {
                Kind = "Refund",
                Allocations = []
            })).StatusCode);

        var abandoned = await Post(data.Preparer, "customer-receipts", receipt with
        {
            Reference = "EFT-0"
        });

        await Post(data.Preparer, $"customer-receipts/{abandoned}/discard", null);
        var receiptId = await Post(data.Preparer, "customer-receipts", receipt);
        Assert.All(await Documents(data, customer), item => Assert.Equal(0m, item.Allocated));
        await Refused(data.Preparer, $"customer-receipts/{receiptId}/post", null);
        Assert.Equal(HttpStatusCode.Forbidden, (await journalsOnly.PostAsync(Root + $"customer-receipts/{receiptId}/post", null)).StatusCode);
        await Post(data.Approver, $"customer-receipts/{receiptId}/post", null);
        var received = await Receipt(data, receiptId);
        Assert.Equal(("Posted", 14_600m, 400m), (received.Status, received.Allocated, received.Unused));
        Assert.Equal([("1130", 15_000m, 0m), ("1210", 0m, 15_000m)], await Sides(data, received.JournalId));

        // Unused money is set against an invoice later, never beyond what either side has left.
        await Refused(data.Preparer, "customer-allocations", new AllocateCustomerCreditRequest(receiptId, second.Id, 500m, Date(3, 5)));
        await Refused(data.Preparer, "customer-allocations", new AllocateCustomerCreditRequest(receiptId, second.Id, 400m, Date(2, 20)));
        await Post(data.Preparer, "customer-allocations", new AllocateCustomerCreditRequest(receiptId, second.Id, 400m, Date(3, 5)));

        // A deposit is a liability until it is used; part of it goes back to the customer.
        var deposit = await Posted(data, receipt with
        {
            Kind = "Deposit",
            ReceiptDate = Date(3, 5),
            Reference = "DEP-1",
            Amount = 2_000m,
            Allocations = []
        });

        Assert.Equal([("1130", 2_000m, 0m), ("2300", 0m, 2_000m)], await Sides(data, deposit.JournalId));
        var refundRequest = receipt with
        {
            Kind = "Refund",
            ReceiptDate = Date(3, 10),
            Reference = "REF-1",
            Amount = 500m,
            Allocations = [],
            RefundOfId = deposit.Id
        };

        await Refused(data.Preparer, "customer-receipts", refundRequest with
        {
            Amount = 2_001m
        });

        await Refused(data.Preparer, "customer-receipts", refundRequest with
        {
            ReceiptDate = Date(3, 4)
        });

        var refund = await Posted(data, refundRequest);
        Assert.Equal([("2300", 500m, 0m), ("1130", 0m, 500m)], await Sides(data, refund.JournalId));
        await Post(data.Preparer, "customer-allocations", new AllocateCustomerCreditRequest(deposit.Id, second.Id, 1_000m, Date(3, 12)));
        deposit = await Receipt(data, deposit.Id);
        Assert.Equal((1_000m, 500m, 500m), (deposit.Allocated, deposit.Refunded, deposit.Unused));
        Assert.Equal([("2300", 1_000m, 0m), ("1210", 0m, 1_000m)], await Sides(data, Assert.Single(deposit.Allocations).JournalId));
        await Refused(data.Preparer, "customer-receipts", refundRequest with
        {
            Amount = 501m
        });

        // Two drafts may plan the same unused money; only one can post.
        var overpaid = await Posted(data, receipt with
        {
            ReceiptDate = Date(4, 1),
            Reference = "EFT-2",
            Amount = 300m,
            Allocations = []
        });

        var back = refundRequest with
        {
            ReceiptDate = Date(4, 2),
            Reference = "REF-2",
            Amount = 300m,
            RefundOfId = overpaid.Id
        };

        var twice = await Post(data.Preparer, "customer-receipts", back with
        {
            Reference = "REF-3"
        });

        Assert.Equal([("1210", 300m, 0m), ("1130", 0m, 300m)], await Sides(data, (await Posted(data, back)).JournalId));
        await Refused(data.Approver, $"customer-receipts/{twice}/post", null);

        var account = Assert.Single(await Get<IReadOnlyList<CustomerResponse>>(data.Approver, $"books/{data.BookId}/customers"));
        Assert.Equal(("CLINIC", 1_400m, 500m, 18_600m), (account.Code, account.Balance, account.DepositBalance, account.AvailableCredit));
        Assert.True((await Send(data, new GetCustomerCreditQuery(customer, 18_600m))).Data!.Allowed);
        var over = (await Send(data, new GetCustomerCreditQuery(customer, 18_600.01m))).Data!;
        Assert.False(over.Allowed);
        Assert.Contains("18600.00 of credit left", over.Reason, StringComparison.Ordinal);

        // Ageing, the statement and both control accounts agree.
        var early = Assert.Single((await Aged(data, Date(2, 20))).Rows);
        Assert.Equal((0m, 3_400m, -3_400m), (early.Current + early.Days1To30 + early.Days31To60, early.UnusedCredit, early.Balance));
        var later = Assert.Single((await Aged(data, Date(5, 15))).Rows);
        Assert.Equal((1_400m, 0m, 1_400m, 500m), (later.Days31To60, later.UnusedCredit, later.Balance, later.Deposits));
        var statement = await Get<CustomerStatementResponse>(data.Approver,
            $"customers/{customer}/statement?from={Date(2, 1):yyyy-MM-dd}&to={Date(12, 31):yyyy-MM-dd}");

        Assert.Equal((11_600m, 1_400m, 500m), (statement.Opening, statement.Closing, statement.DepositsHeld));
        Assert.Equal([("Receipt", -3_400m), ("Invoice", 2_400m), ("DepositUsed", 1_400m), ("Receipt", 1_100m), ("Refund", 1_400m)],
            statement.Lines.Select(line => (line.Kind, line.Balance)));

        var reconciliation = await Reconciliation(data);
        Assert.Equal([("1210 Trade receivables", 1_400m, 0m), ("1220 Insurance and scheme receivables", 0m, 0m), ("2300 Customer deposits", 500m, 0m)],
            reconciliation.Rows.Select(row => (row.Account, row.LedgerBalance, row.Difference)));
    }

    private static CreateCustomerRequest Customer(Data data, string code, string kind, decimal? limit)
    {
        return new CreateCustomerRequest(data.BookId, code, kind, "Synthetic customer " + code, null, 30, limit, null);
    }

    private static SalePosting CreditSale(Data data, string key, DateOnly date, Guid customer, decimal net, decimal tax)
    {
        return new SalePosting(data.OwnerId, data.BranchA, key, key, date, TimeProvider.System.GetUtcNow(),
            [new SaleLine("Synthetic medicine", true, net, data.Vat16, 16m, tax)], [], [new SaleCharge(customer, net + tax)]);
    }

    private static DateOnly Date(int month, int day)
    {
        return new DateOnly(Year, month, day);
    }

    private Task<AppResponse<Guid>> Submit(Data data, SalePosting sale)
    {
        return Send(data, new SubmitSaleCommand(sale));
    }

    private async Task<T> Send<T>(Data data, IRequest<T> request)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = data.Tenant;
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private static async Task<IReadOnlyList<SourcePostingResponse>> Queue(Data data, string status)
    {
        return (await Get<LedgerPage<SourcePostingResponse>>(data.Approver, $"books/{data.BookId}/source-postings?status={status}")).Items;
    }

    private static async Task<SourcePostingRunResponse> Retry(HttpClient client)
    {
        using var response = await client.PostAsync(Root + "source-postings/process", null);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<SourcePostingRunResponse>>())!.Data!;
    }

    private static Task<IReadOnlyList<CustomerDocumentResponse>> Documents(Data data, Guid customer)
    {
        return Get<IReadOnlyList<CustomerDocumentResponse>>(data.Approver, $"books/{data.BookId}/customer-documents?customerId={customer}");
    }

    private static async Task<CustomerReceiptResponse> Receipt(Data data, Guid id)
    {
        return (await Get<IReadOnlyList<CustomerReceiptResponse>>(data.Approver, $"books/{data.BookId}/customer-receipts")).Single(item => item.Id == id);
    }

    private static async Task<CustomerReceiptResponse> Posted(Data data, CreateCustomerReceiptRequest request)
    {
        var id = await Post(data.Preparer, "customer-receipts", request);
        await Post(data.Approver, $"customer-receipts/{id}/post", null);
        return await Receipt(data, id);
    }

    private static async Task<IEnumerable<(string, decimal, decimal)>> Sides(Data data, Guid? journal)
    {
        return (await Get<JournalResponse>(data.Approver, $"journals/{journal}")).Lines.Select(line => (line.AccountCode, line.Debit, line.Credit));
    }

    private static Task<AgedReceivablesResponse> Aged(Data data, DateOnly asAt)
    {
        return Get<AgedReceivablesResponse>(data.Approver, $"books/{data.BookId}/aged-receivables?asAt={asAt:yyyy-MM-dd}");
    }

    private static Task<ReceivablesReconciliationResponse> Reconciliation(Data data)
    {
        return Get<ReceivablesReconciliationResponse>(data.Approver, $"books/{data.BookId}/receivables-reconciliation?asAt={Date(12, 31):yyyy-MM-dd}");
    }

    private async Task<Data> Prepare()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, "Accounting");
        var stock = Client(tenant, "stock-clerk", StockPermissions);
        var reviewer = Client(tenant, "stock-reviewer", StockPermissions);
        var owner = await StockPost(stock, "owners", new CreateLegalOwnerRequest("OWNER", "Synthetic pharmacy owner", "TEST-REG"));
        var branch = await Branch(stock, "BRA");
        await StockPost(stock, $"branches/{branch}/owner", new BindBranchOwnerRequest(owner, "Africa/Nairobi"));
        var location = await StockPost(stock, "locations", new CreateLocationRequest(branch, "AVAILABLE", "Branch A store", "Available"));
        var product = await StockPost(stock, "products", new CreateProductRequest("SYN", "Synthetic stock", "Retail", "each", null, "Synthetic maker", "", false,
            "Fixture master", "1", "Test use only"));

        await StockPost(reviewer, $"products/{product}/approve", new ApprovalRequest("Reviewed fixture master"));
        var batch = await StockPost(stock, "batches", new CreateBatchRequest(owner, product, "LOT-A", Today.AddDays(400)));
        var preparer = Client(tenant, "receivables-clerk", Accountant);
        var approver = Client(tenant, "receivables-approver", Accountant);
        var book = await Post(approver, "books", new CreateBookRequest(owner, "MAIN", Year));
        await Post(approver, $"books/{book}/tax-codes/kenya-template", null, typed: false);
        var codes = await Get<IReadOnlyList<TaxCodeResponse>>(approver, $"books/{book}/tax-codes");
        var vat16 = codes.Single(code => code.Code == "VAT16").Id;
        await Post(approver, "product-tax", new SetProductTaxRequest(book, product, vat16, Date(1, 1), "5110", "2", "BX", "U", "KE"));
        var accounts = (await Get<IReadOnlyList<AccountResponse>>(approver, $"books/{book}/accounts")).ToDictionary(item => item.Code, item => item.Id);
        return new Data(tenant, stock, reviewer, preparer, approver, owner, branch, location, product, batch, book, accounts, vat16,
            codes.Single(code => code.Code == "EXEMPT").Id);
    }

    private HttpClient Client(Guid tenant, string actor, string permissions)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", actor);
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        client.DefaultRequestHeaders.Add("X-Test-Mfa", "true");
        return client;
    }

    private static async Task<Guid> Branch(HttpClient client, string code)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/operations/branches", new CreateBranchRequest(code, code));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AppResponse<BranchResponse>>())!.Data!.Id;
    }

    private static async Task<Guid> StockPost(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Stock + route, null) : await client.PostAsJsonAsync(Stock + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data;
    }

    /// <summary>Posts and returns the new id; routes that answer with something else pass typed: false.</summary>
    private static async Task<Guid> Post(HttpClient client, string route, object? body, bool typed = true)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return typed ? (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>())!.Data : Guid.Empty;
    }

    private static async Task Refused(HttpClient client, string route, object? body)
    {
        using var response = body is null ? await client.PostAsync(Root + route, null) : await client.PostAsJsonAsync(Root + route, body);
        Assert.True(response.StatusCode == HttpStatusCode.UnprocessableEntity, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task<T> Get<T>(HttpClient client, string route)
    {
        using var response = await client.GetAsync(Root + route);
        Assert.True(response.IsSuccessStatusCode, $"{route} {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private sealed record Data(Guid Tenant, HttpClient Stock, HttpClient StockReviewer, HttpClient Preparer, HttpClient Approver, Guid OwnerId, Guid BranchA,
        Guid LocationA, Guid ProductA, Guid BatchA, Guid BookId, Dictionary<string, Guid> Accounts, Guid Vat16, Guid Exempt) : IDisposable
    {
        public void Dispose()
        {
            Stock.Dispose();
            StockReviewer.Dispose();
            Preparer.Dispose();
            Approver.Dispose();
        }
    }
}
