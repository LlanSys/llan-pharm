using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class CompleteUnusedBudgetReturnValidator : AbstractValidator<CompleteUnusedBudgetReturnCommand>
{
    public CompleteUnusedBudgetReturnValidator()
    {
        RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Request.Proof).NotNull();
        When(x => x.Request.Proof is not null, () =>
        {
            RuleFor(x => x.Request.Proof.ReturnId).NotEmpty();
            RuleFor(x => x.Request.Proof.WindowId).NotEmpty();
            RuleFor(x => x.Request.Proof.DeviceId).NotEmpty();
            RuleFor(x => x.Request.Proof.InstallationId).NotEmpty();
            RuleFor(x => x.Request.Proof.AllocationCount).InclusiveBetween(1, StockBudgetReturnProtocol.MaximumAllocations);
            RuleFor(x => x.Request.Proof.ManifestHash).NotEmpty().Length(64).Matches("^[0-9A-F]{64}$");
            RuleFor(x => x.Request.Proof.Challenge).NotEmpty().MaximumLength(2000);
            RuleFor(x => x.Request.Proof.Signature).NotEmpty().MaximumLength(100);
        });
    }
}
