using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class ApproveFixedAssetValidator : AbstractValidator<ApproveFixedAssetCommand>
{
    public ApproveFixedAssetValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
