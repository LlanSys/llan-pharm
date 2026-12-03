using FluentValidation;
namespace LP.Application.Features.Operations.StockJournal;

public sealed class GetOfflineStaffAssignmentsQueryValidator : AbstractValidator<GetOfflineStaffAssignmentsQuery>
{
    public GetOfflineStaffAssignmentsQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(0, 1000);
    }
}
