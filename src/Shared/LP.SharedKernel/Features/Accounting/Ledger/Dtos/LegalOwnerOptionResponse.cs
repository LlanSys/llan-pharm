namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record LegalOwnerOptionResponse(Guid Id, string Code, string Name, string Currency, Guid? BookId);
