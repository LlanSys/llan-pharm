namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ProductPackChangeResponse(Guid Id, Guid PackId, int PackVersion, DateTimeOffset? PackEndedAt,
    string Action, string? ProposedName, long? ProposedUnits, string Reason, string PreparedBy, DateTimeOffset PreparedAt,
    bool? Approved, string? ReviewedBy, DateTimeOffset? ReviewedAt, string? ReviewEvidence, Guid? ReplacementId);
