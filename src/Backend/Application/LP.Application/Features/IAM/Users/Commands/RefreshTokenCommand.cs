using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Dtos.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Application.Features.IAM.Users.Commands;

public sealed record RefreshTokenCommand(RefreshTokenRequest Request) : IRequest<AppResponse<RefreshTokenResponse>>, INoCacheInvalidation;
