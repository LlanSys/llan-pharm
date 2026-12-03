using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateBatchValidator : AbstractValidator<CreateBatchCommand>
{
    public CreateBatchValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.LegalOwnerId).NotEmpty();
            RuleFor(command => command.Request.ProductId).NotEmpty();
            RuleFor(command => command.Request.Lot).NotEmpty().MaximumLength(80);
            RuleFor(command => command.Request.ExpiryDate).GreaterThan(DateOnly.MinValue);
            RuleFor(command => command.Request).Must(x => x.ExpiryDate.HasValue != x.ExpiryNotApplicable)
                .WithMessage("Enter the expiry date or explicitly confirm that expiry does not apply.");
        });
    }
}
