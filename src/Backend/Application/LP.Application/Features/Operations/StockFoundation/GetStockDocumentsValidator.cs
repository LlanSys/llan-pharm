using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class GetStockDocumentsValidator : AbstractValidator<GetStockDocumentsQuery>
{
    public GetStockDocumentsValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(0, 10000);
    }
}
