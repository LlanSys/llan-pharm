using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.Enrollment;

public sealed record IssueEnrollmentCommand(IssueEnrollmentRequest Request) : IRequest<AppResponse<EnrollmentInvitationResponse>>, INoCacheInvalidation;
