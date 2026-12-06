using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Commands;

public sealed record VerifyPasswordResetOtpCommand(VerifyPasswordResetOtpRequest Request)
    : IRequest<AppResponse<PasswordResetOtpVerificationResponse>>, INoCacheInvalidation;
