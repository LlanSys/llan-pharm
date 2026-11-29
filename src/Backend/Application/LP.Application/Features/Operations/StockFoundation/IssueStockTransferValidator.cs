using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class IssueStockTransferValidator : AbstractValidator<IssueStockTransferCommand>
{
    public IssueStockTransferValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
