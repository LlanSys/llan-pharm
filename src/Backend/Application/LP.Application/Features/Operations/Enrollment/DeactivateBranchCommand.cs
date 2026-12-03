using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.Enrollment;

public sealed record DeactivateBranchCommand(Guid BranchId) : IRequest<AppResponse<bool>>;
