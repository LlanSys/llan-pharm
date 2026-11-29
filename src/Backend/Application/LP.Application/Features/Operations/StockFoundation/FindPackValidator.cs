using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class FindPackValidator : AbstractValidator<FindPackQuery>
{
    public FindPackValidator()
    {
        RuleFor(query => query.Barcode).NotEmpty().MaximumLength(80);
    }
}
