using FluentValidation;

namespace LP.Application.Features.Accounting.Receivables;

public sealed class PostCustomerReceiptValidator : AbstractValidator<PostCustomerReceiptCommand>
{
    public PostCustomerReceiptValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
