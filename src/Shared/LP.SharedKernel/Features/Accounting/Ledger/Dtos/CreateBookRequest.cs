namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record CreateBookRequest(Guid LegalOwnerId, string Code, int FirstYear);
