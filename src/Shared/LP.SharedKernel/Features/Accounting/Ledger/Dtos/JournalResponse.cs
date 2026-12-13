namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record JournalResponse(JournalSummaryResponse Summary, IReadOnlyList<JournalLineResponse> Lines);
