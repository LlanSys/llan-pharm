namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record InteractionSourceNote(string Scope, string Source, string Release, DateTimeOffset CheckedAt,
    DateTimeOffset? SourceValidUntil);
