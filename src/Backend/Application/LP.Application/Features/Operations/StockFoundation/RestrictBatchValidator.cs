using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class RestrictBatchValidator : AbstractValidator<RestrictBatchCommand>
{
    public RestrictBatchValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.OperationId).NotEmpty();
            RuleFor(command => command.Request.Reason).NotEmpty().MaximumLength(240);
        });
    }
}
