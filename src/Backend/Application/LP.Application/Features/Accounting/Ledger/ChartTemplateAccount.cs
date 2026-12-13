using LP.Domain.Features.Accounting.Ledger.Enums;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed record ChartTemplateAccount(string Code, string Name, AccountType Type, string? ParentCode, bool IsHeader = false,
    bool IsControl = false, bool RequiresBranch = false, string? SystemKey = null, string? Role = null);
