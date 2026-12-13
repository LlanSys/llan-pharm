using FluentValidation;

namespace LP.Application.Features.Accounting.Ledger;

public sealed class GetLegalOwnerOptionsValidator : AbstractValidator<GetLegalOwnerOptionsQuery>
{
    public GetLegalOwnerOptionsValidator()
    {
        RuleFor(query => query).NotNull();
    }
}
