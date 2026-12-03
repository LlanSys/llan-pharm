namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record DiagnosisCatalogEntry(string Key, string System, string Release, string Code, string Display,
    string Source, string ApprovalReference);
