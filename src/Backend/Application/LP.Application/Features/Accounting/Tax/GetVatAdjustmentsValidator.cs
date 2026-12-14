using FluentValidation;

namespace LP.Application.Features.Accounting.Tax;

public sealed class GetVatAdjustmentsValidator : AbstractValidator<GetVatAdjustmentsQuery>
{
    public GetVatAdjustmentsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
