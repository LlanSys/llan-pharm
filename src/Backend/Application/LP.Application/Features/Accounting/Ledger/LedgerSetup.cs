using LP.Domain.Features.Accounting.Ledger.Entities;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>The entities of a new set of books: the pharmacy chart, its posting roles and the first fiscal year.</summary>
public sealed record LedgerSetup(AccountingBook Book, IReadOnlyList<LedgerAccount> Accounts, IReadOnlyList<PostingRoleMapping> Roles,
    FiscalYear Year, IReadOnlyList<FiscalPeriod> Periods)
{
    public static LedgerSetup Create(Guid tenantId, Guid legalOwnerId, string code, string name, string currency, int firstYear, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        var book = new AccountingBook(legalOwnerId, code.Trim().ToUpperInvariant(), name, currency, actor) { TenantId = tenantId };
        var accounts = new List<LedgerAccount>();
        var roles = new List<PostingRoleMapping>();
        var byCode = new Dictionary<string, LedgerAccount>(StringComparer.Ordinal);

        foreach (var item in PharmacyChartTemplate.Accounts)
        {
            var parent = item.ParentCode is null ? null : (Guid?)byCode[item.ParentCode].Id;
            var account = new LedgerAccount(book.Id, item.Code, item.Name, item.Type, parent, item.IsHeader, item.IsControl,
                item.RequiresBranch, item.SystemKey, actor) { TenantId = tenantId };
            byCode.Add(item.Code, account);
            accounts.Add(account);

            if (item.Role is not null)
            {
                roles.Add(new PostingRoleMapping(book.Id, item.Role, account.Id, actor) { TenantId = tenantId });
            }
        }

        var year = OpenYear(tenantId, book.Id, firstYear, actor, out var periods);
        return new LedgerSetup(book, accounts, roles, year, periods);
    }

    public static FiscalYear OpenYear(Guid tenantId, Guid bookId, int year, string actor, out IReadOnlyList<FiscalPeriod> periods)
    {
        var fiscalYear = new FiscalYear(bookId, year, actor) { TenantId = tenantId };
        var created = fiscalYear.CreatePeriods(actor);

        foreach (var period in created)
        {
            period.TenantId = tenantId;
        }

        periods = created;
        return fiscalYear;
    }
}
