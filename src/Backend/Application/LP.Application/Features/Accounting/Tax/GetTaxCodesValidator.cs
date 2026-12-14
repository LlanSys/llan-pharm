using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class GetTaxCodesValidator : AbstractValidator<GetTaxCodesQuery>
{
    public GetTaxCodesValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
