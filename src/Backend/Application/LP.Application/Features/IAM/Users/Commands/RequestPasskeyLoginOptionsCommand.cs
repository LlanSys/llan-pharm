using LP.Application.Contracts.Interfaces.Common;
using System.Text.Json;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.IAM.Users.Commands;

public record RequestPasskeyLoginOptionsCommand(string? Username) : IRequest<AppResponse<PasskeyLoginOptionsResponse>>, INoCacheInvalidation;
