namespace LP.Application.Features.Accounting.Posting;

/// <summary>One side of an automatic posting, expressed as a posting role rather than an account.</summary>
public sealed record PostingLine(string Role, Guid? BranchId, decimal Debit, decimal Credit, string? Narration = null);
