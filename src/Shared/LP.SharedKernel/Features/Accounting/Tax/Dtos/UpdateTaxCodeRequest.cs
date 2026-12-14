namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record UpdateTaxCodeRequest(string Name, bool InputRecoverable, bool IsActive, string? KraTaxType);
