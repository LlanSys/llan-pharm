namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record CreateAccountRequest(Guid BookId, string Code, string Name, string Type, Guid? ParentId, bool IsHeader,
    bool IsControl, bool RequiresBranch);
