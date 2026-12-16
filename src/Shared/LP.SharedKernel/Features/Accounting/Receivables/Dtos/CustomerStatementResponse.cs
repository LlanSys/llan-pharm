namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

public sealed record CustomerStatementResponse(Guid CustomerId, string Code, string Name, DateOnly From, DateOnly To, decimal Opening,
    IReadOnlyList<CustomerStatementLine> Lines, decimal Closing, decimal DepositsHeld);
