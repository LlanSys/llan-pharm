using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Application.Features.Accounting.Tax;

public sealed record TaxTemplateCode(string Code, string Name, TaxTreatment Treatment, bool InputRecoverable, string KraTaxType,
    decimal RatePercent);
