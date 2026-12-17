namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>One line of the close checklist. A failed check that cannot be overridden must be put right first.</summary>
public sealed record CloseCheckResponse(string Title, string Status, string Detail, bool CanOverride);
