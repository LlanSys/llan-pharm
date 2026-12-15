namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record SupplierStatementResponse(Guid SupplierId, string Code, string Name, DateOnly From, DateOnly To, decimal Opening,
    IReadOnlyList<SupplierStatementLine> Lines, decimal Closing);
