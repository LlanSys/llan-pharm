using FluentValidation;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class GetCustomerReceiptsValidator : AbstractValidator<GetCustomerReceiptsQuery>
{
    public GetCustomerReceiptsValidator()
    {
        RuleFor(query => query.BookId).NotEmpty();
        RuleFor(query => query.Status).Must(ReceivablesValidation.IsStatusFilter).WithMessage("Choose draft, posted or discarded.");
    }
}
