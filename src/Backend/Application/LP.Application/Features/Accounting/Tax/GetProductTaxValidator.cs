using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class GetProductTaxValidator : AbstractValidator<GetProductTaxQuery>
{
    public GetProductTaxValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
