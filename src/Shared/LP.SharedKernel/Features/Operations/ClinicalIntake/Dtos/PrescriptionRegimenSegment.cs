namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionRegimenSegment(string Schedule, decimal Dose, string Unit, string Route,
    DateTimeOffset StartsAt, DateTimeOffset EndsBefore, int? IntervalHours, IReadOnlyList<DateTimeOffset>? Occurrences,
    int? MaxIn24Hours, string? AsNeededFor, string MealTiming);
