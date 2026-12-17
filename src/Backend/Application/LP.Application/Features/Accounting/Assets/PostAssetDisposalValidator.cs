using FluentValidation;

namespace LP.Application.Features.Accounting.Assets;

public sealed class PostAssetDisposalValidator : AbstractValidator<PostAssetDisposalCommand>
{
    public PostAssetDisposalValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
    }
}
