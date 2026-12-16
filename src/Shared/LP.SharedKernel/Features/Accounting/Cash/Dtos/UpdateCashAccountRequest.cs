namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

public sealed record UpdateCashAccountRequest(string Name, string? AccountNumber, StatementLayoutDto? Layout, bool IsActive);
