using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class AssignOfflineStaffValidator : AbstractValidator<AssignOfflineStaffCommand>
{
    public AssignOfflineStaffValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.BranchId).NotEmpty(); RuleFor(x => x.Request.ActorId).NotEmpty().MaximumLength(100); RuleFor(x => x.Request.Reason).NotEmpty().MaximumLength(1000); });
    }
}
