using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class DiscardWriteDownValidator : AbstractValidator<DiscardWriteDownCommand>
{
    public DiscardWriteDownValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
