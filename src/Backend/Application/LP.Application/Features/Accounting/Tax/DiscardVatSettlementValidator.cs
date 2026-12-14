using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class DiscardVatSettlementValidator : AbstractValidator<DiscardVatSettlementCommand>
{
    public DiscardVatSettlementValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
