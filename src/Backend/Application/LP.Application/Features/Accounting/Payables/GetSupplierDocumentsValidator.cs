using FluentValidation;

namespace LP.Application.Features.Accounting.Payables;

public sealed class GetSupplierDocumentsValidator : AbstractValidator<GetSupplierDocumentsQuery>
{
    public GetSupplierDocumentsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Kind).Must(PayablesValidation.IsKindFilter).WithMessage("Choose Invoice or CreditNote.");
        RuleFor(query => query.Status).Must(PayablesValidation.IsStatusFilter).WithMessage("Choose Draft, Posted or Discarded.");
    }
}
