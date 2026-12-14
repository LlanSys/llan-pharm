using FluentValidation;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Stock;

public sealed class ProcessStockPostingsValidator : AbstractValidator<ProcessStockPostingsCommand>
{
    public ProcessStockPostingsValidator()
    {
        RuleFor(command => command).NotNull();
    }
}
