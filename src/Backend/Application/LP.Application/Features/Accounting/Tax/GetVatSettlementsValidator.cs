using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class GetVatSettlementsValidator : AbstractValidator<GetVatSettlementsQuery>
{
    public GetVatSettlementsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
