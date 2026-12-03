using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class SettleInventoryWindowValidator : AbstractValidator<SettleInventoryWindowCommand>
{
    public SettleInventoryWindowValidator()
    {
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () => { RuleFor(x => x.Request.OperationId).NotEmpty(); RuleFor(x => x.Request.Proof).NotNull().SetValidator(new JournalDeviceProofValidator()); RuleFor(x => x.Request.ManifestHash).NotEmpty().Matches("^[0-9A-F]{64}$"); RuleFor(x => x.Request.FinalHash).NotEmpty().Matches("^[0-9A-F]{64}$"); RuleFor(x => x.Request.AllocationCount).InclusiveBetween(1, 5000); RuleFor(x => x.Request.FinalSequence).InclusiveBetween(0, 10000); });
    }
}
