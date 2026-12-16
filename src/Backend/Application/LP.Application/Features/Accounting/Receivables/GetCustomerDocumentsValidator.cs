using FluentValidation;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetCustomerDocumentsValidator : AbstractValidator<GetCustomerDocumentsQuery>
{
    public GetCustomerDocumentsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Kind).Must(ReceivablesValidation.IsDocumentFilter).WithMessage("Choose invoices or credit notes.");
    }
}
