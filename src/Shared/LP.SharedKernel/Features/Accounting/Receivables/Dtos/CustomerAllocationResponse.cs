namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>Applied is false while the receipt it comes from is still a draft. JournalId is set when a deposit was used.</summary>
public sealed record CustomerAllocationResponse(Guid Id, Guid InvoiceId, string InvoiceReference, decimal Amount, DateOnly EffectiveDate,
    bool Applied, Guid? JournalId);
