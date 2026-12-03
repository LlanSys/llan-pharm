using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class CloseAuthorityWindowValidator : AbstractValidator<CloseAuthorityWindowCommand>
{
    public CloseAuthorityWindowValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000);
    }
}
