namespace LP.SharedKernel.Features.Operations.StockJournal.Dtos;

public sealed record JournalGrantState(Guid GrantId, string State, DateTimeOffset? RecalledAt = null);
