using LP.Application.Features.Shared.Dashboard.QueryHandlers;
using LP.Domain.Features.IAM.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard.Dtos;
using MediatR;

namespace LP.Application.Features.Shared.Dashboard.QueryHandlers;

internal sealed class GetDashboardSummaryQueryHandler(IIamUnitOfWork unitOfWork)
    : IRequestHandler<GetDashboardSummaryQuery, AppResponse<DashboardSummaryResponse>>
{
    public async Task<AppResponse<DashboardSummaryResponse>> Handle(GetDashboardSummaryQuery query, CancellationToken cancellationToken)
    {
        var summary = await unitOfWork.UserRepository.ListAsync(users => users
            .GroupBy(user => 1).Select(group => new DashboardSummaryResponse(
                group.Count(), group.Count(user => user.IsActive),
                group.Count(user => user.IsActive && !user.EmailConfirmed), group.Count(user => !user.IsActive))), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(summary.FirstOrDefault() ?? new DashboardSummaryResponse(0, 0, 0, 0));
    }
}
