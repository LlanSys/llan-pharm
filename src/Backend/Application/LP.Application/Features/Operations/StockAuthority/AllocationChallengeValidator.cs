using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class AllocationChallengeValidator : AbstractValidator<AllocationChallengeCommand>
{
    public AllocationChallengeValidator()
    {
        RuleFor(x => x.Request.DeviceId).NotEmpty();
        RuleFor(x => x.Request.InstallationId).NotEmpty();
        RuleFor(x => x.Request.Page).InclusiveBetween(0, 10000);
    }
}
