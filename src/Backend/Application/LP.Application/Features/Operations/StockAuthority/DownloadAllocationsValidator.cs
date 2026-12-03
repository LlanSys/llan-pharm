using FluentValidation;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed class DownloadAllocationsValidator : AbstractValidator<DownloadAllocationsCommand>
{
    public DownloadAllocationsValidator()
    {
        RuleFor(x => x.Request.DeviceId).NotEmpty();
        RuleFor(x => x.Request.InstallationId).NotEmpty();
        RuleFor(x => x.Request.Page).InclusiveBetween(0, 10000);
        RuleFor(x => x.Request.Challenge).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Request.Signature).NotEmpty().MaximumLength(100);
    }
}
