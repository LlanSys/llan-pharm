namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

public sealed record CreateCashAccountRequest(Guid BookId, Guid AccountId, Guid? BranchId, string Kind, string Name, string? AccountNumber, StatementLayoutDto? Layout);
