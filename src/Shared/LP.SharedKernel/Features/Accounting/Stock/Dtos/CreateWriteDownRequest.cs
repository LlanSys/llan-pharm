namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public sealed record CreateWriteDownRequest(Guid BookId, Guid BranchId, Guid ProductId, decimal Amount, DateOnly TransactionDate,
    string Reason);
