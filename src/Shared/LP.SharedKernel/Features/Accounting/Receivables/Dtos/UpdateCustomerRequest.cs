namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

public sealed record UpdateCustomerRequest(string Name, string? KraPin, int PaymentTermsDays, decimal? CreditLimit, bool IsActive);
