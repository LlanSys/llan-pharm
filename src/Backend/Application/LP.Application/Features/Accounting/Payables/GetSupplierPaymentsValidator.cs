using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class GetSupplierPaymentsValidator : AbstractValidator<GetSupplierPaymentsQuery>
{
    public GetSupplierPaymentsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
    }
}
