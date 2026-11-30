using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class OpenAuthorityWindowValidator : AbstractValidator<OpenAuthorityWindowCommand>
{
    public OpenAuthorityWindowValidator()
    {
        RuleFor(x => x.Request.OperationId).NotEmpty();
        RuleFor(x => x.Request.DeviceId).NotEmpty();
        RuleFor(x => x.Request.Reference).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Request.DurationMinutes).InclusiveBetween(1, 720);
    }
}
