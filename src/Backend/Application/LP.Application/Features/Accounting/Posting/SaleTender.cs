namespace LP.Application.Features.Accounting.Posting;

/// <summary>Money taken for a sale, after change, or given back for a return. The same method may appear more than once.</summary>
public sealed record SaleTender(SaleTenderMethod Method, decimal Amount);
