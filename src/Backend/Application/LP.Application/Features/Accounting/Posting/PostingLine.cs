namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// One side of an automatic posting, expressed as a posting role rather than an account. A taxed line (a sale or purchase line)
/// carries the tax applied to it; its VAT goes on a separate line to the VAT role.
/// </summary>
public sealed record PostingLine(string Role, Guid? BranchId, decimal Debit, decimal Credit, string? Narration = null, PostingTax? Tax = null);
