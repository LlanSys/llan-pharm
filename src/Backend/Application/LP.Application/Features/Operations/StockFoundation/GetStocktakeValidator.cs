using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed class GetStocktakeValidator : AbstractValidator<GetStocktakeQuery>
{
    public GetStocktakeValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
