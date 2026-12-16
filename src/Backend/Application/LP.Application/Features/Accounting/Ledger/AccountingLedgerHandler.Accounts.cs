using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<IReadOnlyList<AccountResponse>>> Handle(GetAccountsQuery request, CancellationToken ct)
    {
        IReadOnlyList<AccountResponse> rows = await unit.Accounts.ListAsync(query => query.Where(account => account.BookId == request.BookId)
            .OrderBy(account => account.Code)
            .Select(account => new AccountResponse(account.Id, account.Code, account.Name, account.Type.ToString(), account.ParentId,
                account.IsHeader, account.IsControl, account.RequiresBranch, account.IsActive, account.SystemKey)), ct).ConfigureAwait(false);

        return AppResponses.Success(rows);
    }

    public Task<AppResponse<Guid>> Handle(CreateAccountCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            if (await BookAsync(input.BookId, ct).ConfigureAwait(false) is null)
            {
                return Fail("Choose an existing set of books.");
            }

            var code = input.Code.Trim().ToUpperInvariant();

            if (await unit.Accounts.AnyAsync(account => account.BookId == input.BookId && account.Code == code, ct).ConfigureAwait(false))
            {
                return Fail("Another account in this set of books already uses this code.");
            }

            var type = Enum.Parse<AccountType>(input.Type);

            if (input.ParentId.HasValue)
            {
                var parent = await unit.Accounts.FirstOrDefaultAsync(account => account.Id == input.ParentId.Value && account.BookId == input.BookId, ct)
                    .ConfigureAwait(false);

                if (parent is null || !parent.IsHeader || parent.Type != type)
                {
                    return Fail("Choose a header account of the same type as the parent.");
                }
            }

            var row = new LedgerAccount(input.BookId, code, input.Name, type, input.ParentId, input.IsHeader, input.IsControl,
                input.RequiresBranch, null, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.Accounts.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(UpdateAccountCommand request, CancellationToken ct)
    {
        var current = await unit.Accounts.FirstOrDefaultAsync(account => account.Id == request.Id, ct).ConfigureAwait(false);

        if (current is null)
        {
            return Fail("The account was not found.");
        }

        return await WriteAsync(current.BookId, async () =>
        {
            var row = await unit.Accounts.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The account was not found.");
            }

            if (!request.Request.IsActive && row.SystemKey is not null)
            {
                return Fail("The ledger relies on this account. It cannot be deactivated.");
            }

            if (!request.Request.IsActive && await unit.PostingRoles.AnyAsync(mapping => mapping.AccountId == row.Id, ct).ConfigureAwait(false))
            {
                return Fail("A posting role uses this account. Map the role to another account first.");
            }

            if ((!request.Request.IsActive || request.Request.RequiresBranch != row.RequiresBranch)
                && await unit.CashAccounts.AnyAsync(item => item.AccountId == row.Id, ct).ConfigureAwait(false))
            {
                return Fail("This is a registered cash account. It stays active and keeps its branch rule.");
            }

            if (request.Request.RequiresBranch && !row.RequiresBranch
                && await unit.JournalLines.AnyAsync(line => line.AccountId == row.Id && line.BranchId == null, ct).ConfigureAwait(false))
            {
                return Fail("Existing lines on this account have no branch, so a branch cannot become required.");
            }

            row.Update(request.Request.Name, request.Request.RequiresBranch, Actor, Now);
            row.SetActive(request.Request.IsActive, Actor, Now);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<IReadOnlyList<PostingRoleResponse>>> Handle(GetPostingRolesQuery request, CancellationToken ct)
    {
        if (!await unit.Books.AnyAsync(book => book.Id == request.BookId, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<IReadOnlyList<PostingRoleResponse>>("Set of books not found.");
        }

        var mappings = (await unit.PostingRoles.ListAsync(query => query.Where(mapping => mapping.BookId == request.BookId), ct).ConfigureAwait(false))
            .ToDictionary(mapping => mapping.Role, StringComparer.Ordinal);

        var accounts = await AccountsAsync(request.BookId, mappings.Values.Select(mapping => mapping.AccountId), ct).ConfigureAwait(false);
        // Every role is listed, mapped or not, so a book opened before a role existed shows the gap instead of hiding it.
        IReadOnlyList<PostingRoleResponse> rows = PostingRoles.All.Union(mappings.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(role => mappings.TryGetValue(role, out var mapping)
                ? new PostingRoleResponse(mapping.Id, role, mapping.AccountId, accounts[mapping.AccountId].Code, accounts[mapping.AccountId].Name,
                    TemplateAccount(role)?.Code)
                : new PostingRoleResponse(null, role, null, null, null, TemplateAccount(role)?.Code))
            .ToArray();

        return AppResponses.Success(rows);
    }

    public Task<AppResponse<PostingRoleTemplateResponse>> Handle(CompletePostingRolesCommand request, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(request.BookId, ct).ConfigureAwait(false);

            if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
            {
                return AppResponses.Failure<PostingRoleTemplateResponse>("Set of books not found.");
            }

            var mapped = (await unit.PostingRoles.ListAsync(query => query.Where(mapping => mapping.BookId == request.BookId), ct).ConfigureAwait(false))
                .Select(mapping => mapping.Role).ToHashSet(StringComparer.Ordinal);

            var accounts = (await unit.Accounts.ListAsync(query => query.Where(account => account.BookId == request.BookId), ct).ConfigureAwait(false))
                .ToDictionary(account => account.Code, StringComparer.Ordinal);

            List<string> done = [], created = [], skipped = [];

            foreach (var role in PostingRoles.All.Where(role => !mapped.Contains(role)))
            {
                var template = TemplateAccount(role);

                if (template is null)
                {
                    skipped.Add($"{role}: the pharmacy chart has no account for this role; map it yourself.");
                    continue;
                }

                if (!accounts.TryGetValue(template.Code, out var account))
                {
                    if (template.ParentCode is not null && (!accounts.TryGetValue(template.ParentCode, out var parent) || !parent.IsHeader))
                    {
                        skipped.Add($"{role}: account {template.Code} is missing and its heading {template.ParentCode} is not in this chart.");
                        continue;
                    }

                    account = new LedgerAccount(request.BookId, template.Code, template.Name, template.Type,
                        template.ParentCode is null ? null : accounts[template.ParentCode].Id, template.IsHeader, template.IsControl,
                        template.RequiresBranch, template.SystemKey, Actor)
                    {
                        TenantId = tenant.TenantId
                    };

                    await unit.Accounts.CreateAsync(account, ct).ConfigureAwait(false);
                    accounts.Add(account.Code, account);
                    created.Add($"{account.Code} {account.Name}");
                }
                else if (!account.AcceptsPostings || account.Type != template.Type)
                {
                    // An account the owner has changed is theirs: never repurpose it.
                    skipped.Add($"{role}: account {account.Code} is inactive, a heading or of another type; map the role yourself.");
                    continue;
                }

                await unit.PostingRoles.CreateAsync(new PostingRoleMapping(request.BookId, role, account.Id, Actor) { TenantId = tenant.TenantId }, ct)
                    .ConfigureAwait(false);

                done.Add(role);
            }

            await unit.CompleteAsync(ct).ConfigureAwait(false);
            return AppResponses.Success(new PostingRoleTemplateResponse(done, created, skipped));
        }, ct);
    }

    private static ChartTemplateAccount? TemplateAccount(string role)
    {
        return PharmacyChartTemplate.Accounts.FirstOrDefault(account => account.Role == role);
    }

    public Task<AppResponse<Guid>> Handle(SetPostingRoleCommand request, CancellationToken ct)
    {
        return WriteAsync(request.BookId, async () =>
        {
            var account = await unit.Accounts.FirstOrDefaultAsync(item => item.Id == request.Request.AccountId && item.BookId == request.BookId, ct)
                .ConfigureAwait(false);

            if (account is null || !account.AcceptsPostings)
            {
                return Fail("Choose an active account of this set of books that is not a header.");
            }

            var role = request.Request.Role;
            var existing = await unit.PostingRoles.FirstOrDefaultAsync(mapping => mapping.BookId == request.BookId && mapping.Role == role, ct)
                .ConfigureAwait(false);

            if (existing is null)
            {
                var row = new PostingRoleMapping(request.BookId, role, account.Id, Actor) { TenantId = tenant.TenantId };
                await unit.PostingRoles.CreateAsync(row, ct).ConfigureAwait(false);
                return await SaveAsync(row.Id, ct).ConfigureAwait(false);
            }

            var tracked = await unit.PostingRoles.FindByIdAsync(existing.Id, ct).ConfigureAwait(false);
            tracked!.Reassign(account.Id, Actor, Now);
            return await SaveAsync(tracked.Id, ct).ConfigureAwait(false);
        }, ct);
    }
}
