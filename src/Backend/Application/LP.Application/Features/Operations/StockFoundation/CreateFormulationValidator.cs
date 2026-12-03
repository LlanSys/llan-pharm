using FluentValidation;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed class CreateFormulationValidator : AbstractValidator<CreateFormulationCommand>
{
    public CreateFormulationValidator()
    {
        RuleFor(command => command.Request).NotNull();
        When(command => command.Request is not null, () =>
        {
            RuleFor(command => command.Request.Name).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.DosageForm).NotEmpty().MaximumLength(80);
            RuleFor(command => command.Request.Route).NotEmpty().MaximumLength(80);
            RuleFor(command => command.Request.Release).NotEmpty().MaximumLength(80);
            RuleFor(command => command.Request.Source).NotEmpty().MaximumLength(160);
            RuleFor(command => command.Request.SourceVersion).NotEmpty().MaximumLength(80);
            RuleFor(command => command.Request.PermittedUse).NotEmpty().MaximumLength(240);
            RuleFor(command => command.Request.Components).NotNull().Must(lines => lines is not null && lines.Count is> 0 and <= 20).WithMessage("Provide between 1 and 20 lines.");
            RuleForEach(command => command.Request.Components).NotNull().SetValidator(new ComponentValidator());
        });
    }
}
