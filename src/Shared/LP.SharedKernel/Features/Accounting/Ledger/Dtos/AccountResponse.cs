namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record AccountResponse(Guid Id, string Code, string Name, string Type, Guid? ParentId, bool IsHeader,
    bool IsControl, bool RequiresBranch, bool IsActive, string? SystemKey);
